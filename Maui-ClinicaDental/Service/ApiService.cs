// ApiService.cs — Consumo del API REST desde .NET MAUI
// Un solo HttpClient para toda la app. Los ViewModels ya no crean
// su propio HttpClient ni guardan su propia ApiBaseUrl.
//
// URL base según dónde corre la app (¡localhost no es lo mismo en
// todos lados!):
//   Windows / macOS / simulador iOS : http://localhost:5000/api/
//   Emulador Android                : http://10.0.2.2:5000/api/
//     (10.0.2.2 es el alias del emulador para el localhost del PC)
//   Dispositivo físico              : http://<IP-de-tu-PC>:5000/api/
//     (cambia ApiService.BaseUrlOverride por esa IP y abre el puerto
//      5000 en el firewall; el API debe escuchar en 0.0.0.0)
//
// Se usa HTTP en desarrollo para no pelear con el certificado
// autofirmado de HTTPS. En producción, cambia a https://tu-dominio/api/.
//
// Si el API no responde, los métodos GET devuelven null y dejan el
// motivo en UltimoError; los POST devuelven (false, motivo). Las
// páginas muestran entonces los datos de ejemplo y el aviso, en vez
// de romperse. Nunca se lanza la excepción al ViewModel.

using Maui_ClinicaDental.Models;
using Microsoft.Maui.Storage;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Maui_ClinicaDental.Service
{
    public class ApiService
    {
        public static string BaseUrlOverride { get; set; } = string.Empty;
        public static string BaseUrl
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(BaseUrlOverride))
                    return BaseUrlOverride.TrimEnd('/') + "/";
        
#if ANDROID
                return "http://10.0.2.2:5000/";
#else
                return "https://localhost:65350/";
#endif
            }
        }

        private readonly HttpClient _http;
        public string? UltimoError { get; private set; }

        // Login (2026-11-20): el token JWT se guarda en SecureStorage
        // y el rol en Preferences. El token vive en campos estáticos
        // para que todos los ViewModels (cada uno crea su propio
        // ApiService) compartan la misma sesión. Preferences solo
        // guarda si hay sesión, para que App.xaml.cs pueda decidir
        // la página inicial sin esperar a una lectura asíncrona.
        private const string ClaveToken = "token_jwt";
        private const string ClaveSesion = "sesion_activa";
        private static string? _token;
        private static string? _rol;
        // 2026-12-03 (nombre en MainPage): el nombre de usuario de
        // quien inició sesión (lo devuelve el login). Se guarda en
        // Preferences junto con el rol, para que sobreviva al
        // reinicio de la app igual que la sesión.
        private static string? _nombreUsuario;
        public string? RolActual => _rol;
        public string? NombreUsuarioActual => _nombreUsuario;
        public bool EsAdmin => _rol == "Admin";
        // 2026-12-03 (dentista): el Dentista ve solo sus citas (el
        // filtro lo aplica el API con el claim DentistaId del token).
        public bool EsDentista => _rol == "Dentista";
        // 2026-12-03 (roles): para decidir qué pantallas se muestran.
        public bool EsRecepcionista => _rol == "Recepcionista";
        public static bool HaySesionGuardada() => Preferences.Get(ClaveSesion, false);

        // 2026-12-04 (sesión expirada): cuando el API devuelve 401
        // (token vencido) se avisa a la app para que mande al login.
        // El evento se dispara una sola vez por sesión: con el token
        // vencido TODAS las llamadas devuelven 401 y sin la guarda
        // el aviso y la navegación se repetirían en cada llamada.
        public static event Action? SesionExpirada;
        private static bool _sesionExpiradaNotificada;

        public ApiService(HttpClient? http = null)
        {
            _http = http ?? new HttpClient { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromSeconds(10) };
        }

        // POST auth/login — devuelve (true, null) y guarda el token
        // y el rol, o (false, motivo). El token se manda después en
        // cada llamada como: Authorization: Bearer <token>.
        public async Task<(bool Ok, string? Error)> LoginAsync(string usuario, string password)
        {
            UltimoError = null;
            try
            {
                var respuesta = await _http.PostAsJsonAsync("auth/login", new LoginRequest(usuario, password));
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                    return (false, "Usuario o contraseña incorrectos.");
                if (!respuesta.IsSuccessStatusCode)
                    return (false, $"El servidor no aceptó el login ({(int)respuesta.StatusCode}).");

                var datos = await respuesta.Content.ReadFromJsonAsync<LoginRespuestaDto>();
                if (datos is null || string.IsNullOrWhiteSpace(datos.Token))
                    return (false, "El servidor no devolvió un token.");

                _token = datos.Token;
                _rol = datos.Rol;
                _nombreUsuario = datos.NombreUsuario;
                _sesionExpiradaNotificada = false;
                await SecureStorage.SetAsync(ClaveToken, datos.Token);
                Preferences.Set(ClaveSesion, true);
                Preferences.Set("rol_usuario", datos.Rol);
                Preferences.Set("nombre_usuario", datos.NombreUsuario);
                return (true, null);
            }
            catch (HttpRequestException ex)
            {
                return (false, $"No se pudo conectar con el API. Revisa que esté corriendo. Detalle: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, "El API tardó demasiado en responder (timeout de 10 s).");
            }
        }

        // Carga el token guardado (al arrancar o cuando una instancia
        // nueva lo necesita por primera vez).
        public static async Task CargarSesionGuardadaAsync()
        {
            _token = await SecureStorage.GetAsync(ClaveToken);
            _rol = string.IsNullOrWhiteSpace(_token)
                ? null
                : Preferences.Get("rol_usuario", "Recepcionista");
            _nombreUsuario = string.IsNullOrWhiteSpace(_token)
                ? null
                : Preferences.Get("nombre_usuario", string.Empty);
        }

        // 2026-12-04 (sesión expirada): el API devolvió 401 (token
        // vencido). Se borra la sesión y se avisa una sola vez para
        // que la app muestre "Tu sesión expiró" y vuelva al login.
        // No se usa en el cierre manual de sesión (ese ya navega al
        // login desde el menú y no debe mostrar "sesión expirada").
        private static async Task NotificarSesionExpiradaAsync()
        {
            await CerrarSesionAsync();
            if (_sesionExpiradaNotificada)
                return;
            _sesionExpiradaNotificada = true;
            SesionExpirada?.Invoke();
        }

        // Cierra la sesión en todos lados: memoria, SecureStorage y
        // Preferences. La app vuelve a la página de login.
        public static Task CerrarSesionAsync()
        {
            _token = null;
            _rol = null;
            _nombreUsuario = null;
            SecureStorage.Remove(ClaveToken);
            Preferences.Set(ClaveSesion, false);
            Preferences.Remove("rol_usuario");
            Preferences.Remove("nombre_usuario");
            return Task.CompletedTask;
        }

        // Pone el token en el encabezado Authorization antes de cada
        // llamada. Si esta instancia aún no lo tiene en memoria, lo
        // carga del SecureStorage.
        private async Task AplicarTokenAsync()
        {
            if (_token is null)
                await CargarSesionGuardadaAsync();
            _http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(_token)
                ? null
                : new AuthenticationHeaderValue("Bearer", _token);
        }

        // Usuarios (2026-11-20): solo Admin. El servidor devuelve
        // 403 si el usuario logueado no es Admin.
        public async Task<List<UsuarioDto>?> GetUsuariosAsync()
            => await GetAsync<List<UsuarioDto>>("auth/usuarios");

        public async Task<(bool Ok, string? Error)> CrearUsuarioAsync(string nombreUsuario, string password, string rol, int? dentistaId = null)
            => await PostAsync("auth/usuarios", new CrearUsuarioRequest(nombreUsuario, password, rol, dentistaId));

        public async Task<(bool Ok, string? Error)> CambiarEstadoUsuarioAsync(int usuarioId, bool activo)
            => await PutAsync($"auth/usuarios/{usuarioId}/activo", new CambiarEstadoUsuarioRequest(activo));

        public async Task<(bool Ok, string? Error)> RestablecerPasswordAsync(int usuarioId, string passwordNuevo)
            => await PutAsync($"auth/usuarios/{usuarioId}/password", new RestablecerPasswordRequest(passwordNuevo));

        // Bitácora (2026-11-21): solo Admin. Fechas como yyyy-MM-dd
        // (fecha local del consultorio); el servidor las convierte
        // a UTC con la zona de México.
        public async Task<List<BitacoraDto>?> GetBitacoraAsync(
            DateTime? desde = null, DateTime? hasta = null,
            int? usuarioId = null, string? entidad = null, string? accion = null)
        {
            var query = new List<string>();
            if (desde.HasValue) query.Add($"desde={desde.Value:yyyy-MM-dd}");
            if (hasta.HasValue) query.Add($"hasta={hasta.Value:yyyy-MM-dd}");
            if (usuarioId.HasValue) query.Add($"usuarioId={usuarioId.Value}");
            if (!string.IsNullOrWhiteSpace(entidad) && entidad != "Todas") query.Add($"entidad={Uri.EscapeDataString(entidad)}");
            if (!string.IsNullOrWhiteSpace(accion) && accion != "Todas") query.Add($"accion={Uri.EscapeDataString(accion)}");
            var url = query.Count == 0 ? "bitacora" : "bitacora?" + string.Join("&", query);
            return await GetAsync<List<BitacoraDto>>(url);
        }

        // Versión disponible (2026-11-25): GET /version, sin login.
        public async Task<VersionAppDto?> GetVersionAsync()
            => await GetAsync<VersionAppDto>("version");

        // Citas nuevas (2026-11-25): cuántas citas hay con id mayor
        // que desdeId, para el aviso del diente. No devuelve las citas.
        public async Task<NuevasCitasDto?> GetCitasNuevasAsync(int desdeId)
            => await GetAsync<NuevasCitasDto>($"citas/nuevas?desdeId={desdeId}");

        // GET /api/citas/hoy
        public async Task<List<CitaDto>?> GetCitasHoyAsync()
            => await GetAsync<List<CitaDto>>("citas/hoy");

        // GET /api/citas?fecha=yyyy-MM-dd&estado=Programada
        // Sin fecha trae todas; estado "Todas" se omite.
        public async Task<List<CitaDto>?> GetCitasAsync(DateTime? fecha = null, string? estado = null)
        {
            var query = new List<string>();
            if (fecha.HasValue) query.Add($"fecha={fecha.Value:yyyy-MM-dd}");
            if (!string.IsNullOrWhiteSpace(estado) && estado != "Todas")
                query.Add($"estado={Uri.EscapeDataString(estado)}");
            var url = query.Count == 0 ? "citas" : "citas?" + string.Join("&", query);
            return await GetAsync<List<CitaDto>>(url);
        }

        // GET /api/pacientes?buscar=texto
        public async Task<List<PacienteDto>?> GetPacientesAsync(string? buscar = null)
        {
            var url = string.IsNullOrWhiteSpace(buscar)
                ? "pacientes"
                : $"pacientes?buscar={Uri.EscapeDataString(buscar)}";
            return await GetAsync<List<PacienteDto>>(url);
        }

        // GET /api/pacientes/count
        public async Task<int?> GetPacientesCountAsync()
        {
            var count = await GetAsync<int>("pacientes/count");
            return count;
        }

        // GET /api/dentistas
        public async Task<List<DentistaDto>?> GetDentistasAsync()
            => await GetAsync<List<DentistaDto>>("dentistas");

        // Odontograma (2026-12-03): los 32 dientes del paciente en
        // numeración FDI, con Sano por defecto en los sin registro.
        // GET /odontograma/paciente/{pacienteId}
        public async Task<List<OdontogramaDto>?> GetOdontogramaAsync(int pacienteId)
            => await GetAsync<List<OdontogramaDto>>($"odontograma/paciente/{pacienteId}");

        // PUT /odontograma — guarda o actualiza un diente.
        public async Task<(bool Ok, string? Error)> ActualizarDienteAsync(ActualizarDienteRequest request)
            => await PutAsync("odontograma", request);

        // Odontograma por caras (2026-12-03): guarda o actualiza
        // UNA cara del diente. PUT /odontograma/cara — devuelve el
        // diente actualizado (con sus 5 caras y su Estado resumen).
        public async Task<(bool Ok, OdontogramaDto? Diente, string? Error)> ActualizarCaraAsync(ActualizarCaraRequest request)
            => await PutConRespuestaAsync<ActualizarCaraRequest, OdontogramaDto>("odontograma/cara", request);

        // GET /api/tratamientos
        public async Task<List<TratamientoDto>?> GetTratamientosAsync()
            => await GetAsync<List<TratamientoDto>>("tratamientos");

        // Ficha clínica (2026-12-03): la historia del paciente en
        // una sola llamada. GET /pacientes/{id}/ficha-clinica
        public async Task<FichaClinicaDto?> GetFichaClinicaAsync(int pacienteId)
            => await GetAsync<FichaClinicaDto>($"pacientes/{pacienteId}/ficha-clinica");

        // GET /api/pacientes/{id} — para precargar el formulario de edición.
        public async Task<PacienteDto?> GetPacienteAsync(int id)
            => await GetAsync<PacienteDto>($"pacientes/{id}");

        // GET /api/citas/{id} — para precargar el formulario de edición.
        public async Task<CitaDto?> GetCitaAsync(int id)
            => await GetAsync<CitaDto>($"citas/{id}");

        // GET /api/dentistas/{id} y GET /api/tratamientos/{id}.
        public async Task<DentistaDto?> GetDentistaAsync(int id)
            => await GetAsync<DentistaDto>($"dentistas/{id}");

        public async Task<TratamientoDto?> GetTratamientoAsync(int id)
            => await GetAsync<TratamientoDto>($"tratamientos/{id}");

        // POST /api/dentistas y POST /api/tratamientos.
        // CrearDentistaRequest / CrearTratamientoRequest son los mismos
        // records que Actualizar*Request: el servidor usa los mismos
        // campos para crear y para editar, así que se reutilizan.
        public async Task<(bool Ok, string? Error)> CrearDentistaAsync(ActualizarDentistaRequest request)
            => await PostAsync("dentistas", request);

        public async Task<(bool Ok, string? Error)> CrearTratamientoAsync(ActualizarTratamientoRequest request)
            => await PostAsync("tratamientos", request);

        // PUT /api/pacientes/{id}, PUT /api/dentistas/{id},
        // PUT /api/tratamientos/{id} y PUT /api/citas/{id}.
        public async Task<(bool Ok, string? Error)> ActualizarPacienteAsync(int id, ActualizarPacienteRequest request)
            => await PutAsync($"pacientes/{id}", request);

        public async Task<(bool Ok, string? Error)> ActualizarDentistaAsync(int id, ActualizarDentistaRequest request)
            => await PutAsync($"dentistas/{id}", request);

        public async Task<(bool Ok, string? Error)> ActualizarTratamientoAsync(int id, ActualizarTratamientoRequest request)
            => await PutAsync($"tratamientos/{id}", request);

        public async Task<(bool Ok, string? Error)> ActualizarCitaAsync(int id, ActualizarCitaRequest request)
            => await PutAsync($"citas/{id}", request);

        // DELETE /api/pacientes/{id} — baja lógica en el servidor
        // (Activo = false); la fila y su historial quedan intactos.
        public async Task<(bool Ok, string? Error)> EliminarPacienteAsync(int id)
            => await DeleteAsync($"pacientes/{id}");

        // DELETE /api/dentistas/{id} y DELETE /api/tratamientos/{id}:
        // también baja lógica (Activo = false).
        public async Task<(bool Ok, string? Error)> EliminarDentistaAsync(int id)
            => await DeleteAsync($"dentistas/{id}");

        public async Task<(bool Ok, string? Error)> EliminarTratamientoAsync(int id)
            => await DeleteAsync($"tratamientos/{id}");

        // DELETE /api/citas/{id} — borrado real. Si la cita tiene
        // pagos, el servidor devuelve 409 y el mensaje explica que
        // hay que cancelarla en vez de borrarla.
        public async Task<(bool Ok, string? Error)> EliminarCitaAsync(int id)
            => await DeleteAsync($"citas/{id}");

        // POST /api/citas — devuelve (true, null) si el servidor la creó
        // (201 Created) o (false, motivo) si no.
        // POST /api/citas — devuelve la cita creada (2026-11-25: la
        // página marca la cita propia como vista con su id).
        public async Task<(bool Ok, CitaDto? Cita, string? Error)> CrearCitaAsync(NuevaCitaRequest request)
            => await PostConRespuestaAsync<NuevaCitaRequest, CitaDto>("citas", request);

        // POST /api/pacientes
        public async Task<(bool Ok, string? Error)> CrearPacienteAsync(NuevoPacienteRequest request)
            => await PostAsync("pacientes", request);

        // GET /api/pagos?citaId=1&pacienteId=1&desde=2026-11-01&hasta=2026-11-30&metodo=Efectivo
        public async Task<List<PagoDto>?> GetPagosAsync(
            int? citaId = null, DateTime? desde = null, DateTime? hasta = null, string? metodo = null,
            int? pacienteId = null)
        {
            var query = new List<string>();
            if (citaId.HasValue) query.Add($"citaId={citaId.Value}");
            if (pacienteId.HasValue) query.Add($"pacienteId={pacienteId.Value}");
            if (desde.HasValue) query.Add($"desde={desde.Value:yyyy-MM-dd}");
            if (hasta.HasValue) query.Add($"hasta={hasta.Value:yyyy-MM-dd}");
            if (!string.IsNullOrWhiteSpace(metodo) && metodo != "Todos")
                query.Add($"metodo={Uri.EscapeDataString(metodo)}");
            var url = query.Count == 0 ? "pagos" : "pagos?" + string.Join("&", query);
            return await GetAsync<List<PagoDto>>(url);
        }

        // GET /api/pagos/{id}/comprobante
        public async Task<ComprobanteDto?> GetComprobanteAsync(int pagoId)
            => await GetAsync<ComprobanteDto>($"pagos/{pagoId}/comprobante");

        // POST /api/pagos — devuelve (true, null) si se registró (201).
        public async Task<(bool Ok, string? Error)> RegistrarPagoAsync(CrearPagoRequest request)
            => await PostAsync("pagos", request);

        // PUT /api/citas/{id}/estado — cambia solo el Estado.
        public async Task<(bool Ok, string? Error)> CambiarEstadoCitaAsync(int citaId, string estado)
            => await PutAsync($"citas/{citaId}/estado", new CambiarEstadoRequest(estado));

        // Reportes (2026-11-19). Desde/Hasta van como yyyy-MM-dd
        // (fecha local del consultorio); si no se pasan, el servidor
        // usa el mes en curso.
        public async Task<ResumenReporteDto?> GetResumenReportesAsync(DateTime? desde = null, DateTime? hasta = null)
            => await GetAsync<ResumenReporteDto>(ReporteUrl("reportes/resumen", desde, hasta));

        public async Task<List<CobroPorDiaDto>?> GetCobrosPorDiaAsync(DateTime? desde = null, DateTime? hasta = null)
            => await GetAsync<List<CobroPorDiaDto>>(ReporteUrl("reportes/cobros-por-dia", desde, hasta));

        public async Task<List<TratamientoUsoDto>?> GetTratamientosMasUsadosAsync(DateTime? desde = null, DateTime? hasta = null, int top = 10)
        {
            var url = ReporteUrl("reportes/tratamientos-mas-usados", desde, hasta);
            url += (url.Contains('?') ? "&" : "?") + $"top={top}";
            return await GetAsync<List<TratamientoUsoDto>>(url);
        }

        public async Task<List<CitasPorDentistaDto>?> GetCitasPorDentistaAsync(DateTime? desde = null, DateTime? hasta = null)
            => await GetAsync<List<CitasPorDentistaDto>>(ReporteUrl("reportes/citas-por-dentista", desde, hasta));

        private static string ReporteUrl(string ruta, DateTime? desde, DateTime? hasta)
        {
            var query = new List<string>();
            if (desde.HasValue) query.Add($"desde={desde.Value:yyyy-MM-dd}");
            if (hasta.HasValue) query.Add($"hasta={hasta.Value:yyyy-MM-dd}");
            return query.Count == 0 ? ruta : ruta + "?" + string.Join("&", query);
        }

        private async Task<T?> GetAsync<T>(string url)
        {
            UltimoError = null;
            try
            {
                await AplicarTokenAsync();
                var respuesta = await _http.GetAsync(url);
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await NotificarSesionExpiradaAsync();
                    UltimoError = "Sesión expirada. Vuelve a iniciar sesión.";
                    return default;
                }
                respuesta.EnsureSuccessStatusCode();
                return await respuesta.Content.ReadFromJsonAsync<T>();
            }
            catch (HttpRequestException ex)
            {
                UltimoError = $"No se pudo conectar con el API ({_http.BaseAddress}{url}). Revisa que el API esté corriendo. Detalle: {ex.Message}";
                return default;
            }
            catch (TaskCanceledException)
            {
                UltimoError = "El API tardó demasiado en responder (timeout de 10 s).";
                return default;
            }
            catch (Exception ex)
            {
                UltimoError = $"Respuesta inesperada del API: {ex.Message}";
                return default;
            }
        }

        private async Task<(bool Ok, string? Error)> PostAsync<T>(string url, T body)
        {
            try
            {
                await AplicarTokenAsync();
                var respuesta = await _http.PostAsJsonAsync(url, body);
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await NotificarSesionExpiradaAsync();
                    return (false, "Sesión expirada. Vuelve a iniciar sesión.");
                }
                if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                    return (false, "No tienes permiso para hacer eso (se requiere Admin).");
                if (respuesta.IsSuccessStatusCode)
                    return (true, null);

                var detalle = await respuesta.Content.ReadAsStringAsync();
                return (false, $"El servidor no guardó el registro ({(int)respuesta.StatusCode}). {detalle}".Trim());
            }
            catch (HttpRequestException ex)
            {
                return (false, $"No se pudo conectar con el API. Revisa que esté corriendo. Detalle: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, "El API tardó demasiado en responder (timeout de 10 s).");
            }
        }

        // POST que devuelve el objeto creado (201), p. ej. POST /citas.
        // Igual que PostAsync, pero deserializa la respuesta.
        private async Task<(bool Ok, TRespuesta? Respuesta, string? Error)> PostConRespuestaAsync<T, TRespuesta>(string url, T body)
        {
            try
            {
                await AplicarTokenAsync();
                var respuesta = await _http.PostAsJsonAsync(url, body);
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await NotificarSesionExpiradaAsync();
                    return (false, default, "Sesión expirada. Vuelve a iniciar sesión.");
                }
                if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                    return (false, default, "No tienes permiso para hacer eso (se requiere Admin).");
                if (!respuesta.IsSuccessStatusCode)
                {
                    var detalle = await respuesta.Content.ReadAsStringAsync();
                    return (false, default, $"El servidor no guardó el registro ({(int)respuesta.StatusCode}). {detalle}".Trim());
                }
                var creado = await respuesta.Content.ReadFromJsonAsync<TRespuesta>();
                return (true, creado, null);
            }
            catch (HttpRequestException ex)
            {
                return (false, default, $"No se pudo conectar con el API. Revisa que esté corriendo. Detalle: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, default, "El API tardó demasiado en responder (timeout de 10 s).");
            }
        }

        private async Task<(bool Ok, string? Error)> PutAsync<T>(string url, T body)
        {
            try
            {
                await AplicarTokenAsync();
                var respuesta = await _http.PutAsJsonAsync(url, body);
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await NotificarSesionExpiradaAsync();
                    return (false, "Sesión expirada. Vuelve a iniciar sesión.");
                }
                if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                    return (false, "No tienes permiso para hacer eso (se requiere Admin).");
                if (respuesta.IsSuccessStatusCode)
                    return (true, null);

                var detalle = await respuesta.Content.ReadAsStringAsync();
                return (false, $"El servidor no actualizó el registro ({(int)respuesta.StatusCode}). {detalle}".Trim());
            }
            catch (HttpRequestException ex)
            {
                return (false, $"No se pudo conectar con el API. Revisa que esté corriendo. Detalle: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, "El API tardó demasiado en responder (timeout de 10 s).");
            }
        }

        // PUT con respuesta (2026-12-03): como PutAsync, pero
        // deserializa el cuerpo de la respuesta (el diente
        // actualizado, con sus caras y su Estado resumen).
        private async Task<(bool Ok, TResult? Resultado, string? Error)> PutConRespuestaAsync<TBody, TResult>(string url, TBody body)
        {
            try
            {
                await AplicarTokenAsync();
                var respuesta = await _http.PutAsJsonAsync(url, body);
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await NotificarSesionExpiradaAsync();
                    return (false, default, "Sesión expirada. Vuelve a iniciar sesión.");
                }
                if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                    return (false, default, "No tienes permiso para hacer eso (se requiere Admin).");
                if (respuesta.IsSuccessStatusCode)
                    return (true, await respuesta.Content.ReadFromJsonAsync<TResult>(), null);

                var detalle = await respuesta.Content.ReadAsStringAsync();
                return (false, default, $"El servidor no actualizó el registro ({(int)respuesta.StatusCode}). {detalle}".Trim());
            }
            catch (HttpRequestException ex)
            {
                return (false, default, $"No se pudo conectar con el API. Revisa que esté corriendo. Detalle: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, default, "El API tardó demasiado en responder (timeout de 10 s).");
            }
        }

        // DELETE — sin cuerpo. El servidor devuelve 204 (sin contenido)
        // al borrar/dar de baja, y 409 con el motivo si no se puede
        // (una cita con pagos). El detalle se devuelve tal cual para
        // mostrarlo en la alerta, sin el código entre paréntesis.
        private async Task<(bool Ok, string? Error)> DeleteAsync(string url)
        {
            try
            {
                await AplicarTokenAsync();
                var respuesta = await _http.DeleteAsync(url);
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await NotificarSesionExpiradaAsync();
                    return (false, "Sesión expirada. Vuelve a iniciar sesión.");
                }
                if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                    return (false, "No tienes permiso para eliminar (se requiere Admin).");
                if (respuesta.IsSuccessStatusCode)
                    return (true, null);

                var detalle = (await respuesta.Content.ReadAsStringAsync()).Trim().Trim('"');
                return (false, string.IsNullOrWhiteSpace(detalle)
                    ? $"El servidor no eliminó el registro ({(int)respuesta.StatusCode})."
                    : detalle);
            }
            catch (HttpRequestException ex)
            {
                return (false, $"No se pudo conectar con el API. Revisa que esté corriendo. Detalle: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, "El API tardó demasiado en responder (timeout de 10 s).");
            }
        }
    }
}