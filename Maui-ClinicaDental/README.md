# Consultorio Dental — App .NET MAUI

App móvil y de escritorio para un consultorio dental: panel del día, pacientes con ficha clínica y odontograma por caras, citas (con selección de dientes), dentistas, tratamientos, pagos con comprobante, reportes, login con roles (Admin, Recepcionista, Dentista), administración de usuarios y bitácora. Consume el API REST de `ConsultorioDental.Api` y usa SQL Server a través de ese API (la app nunca se conecta directo a la base).

> Estado: funcional de extremo a extremo en local y en dispositivo físico Android (APK Ad Hoc, paquete `com.consultoriodental.app`), sin lentitud en el odontograma. Validado contra `main` (`93a38d6`) el 2026-12-11.

## Tecnologías

- .NET MAUI (`net11.0`: Android, iOS, MacCatalyst, Windows), C# / XAML, Shell. Compila con el SDK de .NET 11 (11.0.100) y Visual Studio 2026.
- Un solo `HttpClient` en `Service/ApiService.cs`; JSON en camelCase.
- Sin base local: todos los datos vienen del API; si no responde, la app muestra datos de ejemplo con un aviso amarillo (`AvisoApi`), en vez de romperse (salvo en Reportes, donde no hay datos de ejemplo).
- Los dibujos del odontograma son `Shapes` puros (Path y Ellipse de `Microsoft.Maui.Controls.Shapes`), sin imágenes ni paquetes nuevos.

## Estructura

```
Maui-ClinicaDental/
├── Pages/                        # Las 17 páginas (namespace Maui_ClinicaDental.Pages)
│   ├── MainPage.xaml(.cs)        # Panel del día: citas del día, buscador, resumen
│   ├── PacientesPage.xaml(.cs)   # Lista con búsqueda; editar, eliminar, ver pagos
│   ├── NuevoPacientePage.xaml(.cs) # Formulario crear/editar (?pacienteId=)
│   ├── FichaClinicaPage.xaml(.cs)  # Ficha clínica del paciente
│   ├── OdontogramaPage.xaml(.cs)   # Odontograma por caras (editar o seleccionar)
│   ├── CitasPage.xaml(.cs)       # Lista con filtro por fecha y estado
│   ├── NuevaCitaPage.xaml(.cs)   # Formulario crear/editar (?citaId=), con dientes
│   ├── PagosPage.xaml(.cs)       # Historial de pagos, filtros y comprobante
│   ├── DentistasPage.xaml(.cs)   # Catálogo de dentistas
│   ├── NuevoDentistaPage.xaml(.cs) # Formulario crear/editar (?dentistaId=)
│   ├── TratamientosPage.xaml(.cs) # Catálogo de tratamientos
│   ├── NuevoTratamientoPage.xaml(.cs) # Formulario crear/editar (?tratamientoId=)
│   ├── ReportesPage.xaml(.cs)    # Resumen, cobros por día, tratamientos, dentistas
│   ├── LoginPage.xaml(.cs)       # Inicio de sesión
│   ├── UsuariosPage.xaml(.cs)    # Administrar usuarios (solo Admin)
│   ├── NuevoUsuarioPage.xaml(.cs) # Formulario crear usuario
│   └── BitacoraPage.xaml(.cs)    # Bitácora de cambios (solo Admin)
├── AppShell.xaml(.cs)            # Shell + 16 rutas registradas + menú lateral
├── App.xaml(.cs)                 # Arranque (MainPage = new AppShell() o LoginPage si no hay sesión)
├── MauiProgram.cs
├── Models/
│   ├── ApiModels.cs              # DTOs del API (con [JsonPropertyName] camelCase)
│   ├── Citas.cs / Pacientes.cs   # Modelos de vista (CitaItem, PacienteItem…)
│   ├── Dentistas.cs / Tratamientos.cs
│   └── CitasHoy.cs
└── Service/
    ├── ApiService.cs             # GET/POST/PUT/DELETE contra el API
    ├── CargandoScope.cs          # Indicador de carga (se activa y se apaga solo)
    ├── ActualizacionService.cs   # Revisión de versión nueva (auto + manual)
    ├── AvisosCitas.cs            # Qué citas nuevas ya vio el usuario
    ├── SeleccionDientes.cs       # Dientes elegidos para una cita nueva
    └── ZonaHoraria.cs            # Hora de México (America/Mexico_City)
```

## Páginas y rutas

| Página | Ruta Shell | Qué hace |
| --- | --- | --- |
| MainPage | `MainPage` (inicio) | Citas del día, buscador, resumen, acciones rápidas, saludo con el usuario |
| PacientesPage | `PacientesPage` (+ `?buscar=`) | Lista, búsqueda, editar, eliminar, ver pagos, ficha y odontograma del paciente |
| NuevoPacientePage | `NuevoPacientePage` (+ `?pacienteId=`) | Formulario crear/editar paciente |
| FichaClinicaPage | `FichaClinicaPage` (+ `?pacienteId=&pacienteNombre=`) | Datos, alertas médicas, tratamientos realizados y pagos |
| OdontogramaPage | `OdontogramaPage` (+ `?pacienteId=&pacienteNombre=&modo=`) | 32 dientes por caras; editar estados o seleccionar dientes para una cita |
| CitasPage | `CitasPage` | Lista con filtros; detalle, cambiar estado, registrar pago, ver pagos, editar, eliminar |
| NuevaCitaPage | `NuevaCitaPage` (+ `?citaId=`) | Formulario crear/editar cita, con selección de dientes |
| PagosPage | `PagosPage` (+ `?citaId=&pacienteId=&pacienteNombre=`) | Historial con filtros, total filtrado y comprobante |
| DentistasPage | `DentistasPage` | Catálogo; alta, edición y baja lógica |
| NuevoDentistaPage | `NuevoDentistaPage` (+ `?dentistaId=`) | Formulario crear/editar dentista |
| TratamientosPage | `TratamientosPage` | Catálogo; alta, edición y baja lógica |
| NuevoTratamientoPage | `NuevoTratamientoPage` (+ `?tratamientoId=`) | Formulario crear/editar tratamiento |
| ReportesPage | `ReportesPage` | Resumen, cobros por día, tratamientos más usados, citas por dentista |
| LoginPage | `LoginPage` | Inicio de sesión (usuario y contraseña; el token va a `SecureStorage`) |
| UsuariosPage | `UsuariosPage` | Lista de usuarios; restablecer contraseña, desactivar/reactivar (solo Admin) |
| NuevoUsuarioPage | `NuevoUsuarioPage` | Formulario crear usuario (usuario, contraseña, rol, dentista) |
| BitacoraPage | `BitacoraPage` | Bitácora con filtros por período y entidad (solo Admin) |

## Decisiones que se tomaron

- **Formularios, no preguntas una por una.** Crear y editar se hacen en una página con todos los campos a la vez (como `NuevoPacientePage`). Las preguntas en pantalla una por una se quitaron porque, si se cancelaba alguna, no se guardaba nada y parecía que no actualizaba.
- **Las listas se desplazan.** La raíz de las páginas de listas es un `Grid` con la lista en una fila `*`, no un `VerticalStackLayout`: con el stack, el `CollectionView` tomaba altura infinita y la página nunca se desplazaba.
- **Editar reutiliza el formulario de alta.** La misma página crea (sin parámetro) o edita (con `?id=`, precargando con `GET /{entidad}/{id}`).
- **Eliminar pacientes, dentistas y tratamientos es baja lógica** (`Activo = false` en el servidor) para no romper el historial. Eliminar una cita es borrado real, bloqueado con 409 si ya tiene pagos.
- **Registrar un pago no cambia el estado de la cita.** Son dos pasos separados: el pago se registra y el estado se cambia aparte.
- **Fechas en hora de México.** `FechaPago` se guarda en UTC en el servidor; la app filtra y muestra en hora local. Las citas se crean y se consultan en hora de México (`Service/ZonaHoraria.cs`), no en la hora del dispositivo: un emulador en UTC guardaba las 09:00 como las 03:00.
- **Comprobante sin API de impresión.** MAUI no tiene impresión multiplataforma: el comprobante se genera como HTML y se abre en el navegador (Ctrl+P) o se comparte por la hoja del sistema.
- **Login con sesión guardada.** El token JWT va a `SecureStorage` y la sesión a `Preferences`, así `App.xaml.cs` puede elegir entre AppShell y LoginPage al arrancar. Si el token expira (401), la app avisa "Tu sesión expiró" y vuelve al Login; un 403 avisa que no tienes permiso. Eliminar solo aparece en los menús si el usuario es Admin.
- **Pantallas por rol.** Admin ve todo; Recepcionista no ve Bitácora ni Administrar usuarios; Dentista tampoco ve Dentistas, Tratamientos ni Reportes, y solo ve sus citas, pagos y pacientes. En el menú, lo que no toca se ve gris y no se puede tocar (MAUI Shell no permite ocultar un `MenuItem`: no tiene `IsVisible` ni colección para quitarlo, así que se deshabilita con `IsEnabled`); en MainPage los botones sí desaparecen. El servidor también lo bloquea.
- **Odontograma por caras, en una fila por arcada.** Cada diente se dibuja con su forma (incisivo, canino, premolar, molar) y su corona dividida en 5 caras, cada cara con su color según su estado. Cada arcada es una sola fila horizontal que se desliza de lado (16 dientes no caben en el ancho del teléfono en vertical; en horizontal se ven los 16 de una vez). El punto de la esquina lo calcula el servidor: dorado = atendido, plateado oscuro = pendiente. La carga es por tandas (arcada superior, luego inferior, con pausas) y las geometrías se comparten, para que Android no se congele al dibujar los 32 dientes.
- **Dientes en la cita.** Desde Nueva cita se abre el odontograma en modo selección y los dientes elegidos se guardan con la cita. El formulario carga los catálogos una sola vez, para que al volver del odontograma no se borre lo ya capturado.
- **Indicador de carga en todas las pantallas.** Cada método que llama al API usa `CargandoScope.Activar(...)` (una línea): el indicador se enciende al entrar y se apaga en cualquier salida, así nunca se queda trabado. Mientras carga, las listas se ocultan para que no parpadee el "No hay registros", y Entrar/Guardar se bloquean.
- **Actualización por APK.** La app se distribuye por APK (Ad Hoc), no por Play Store, así que Android no instala en silencio: la app revisa sola `GET /version` al abrir (una vez por sesión) y avisa con Descargar, y el botón "Buscar actualización" (fijo abajo del menú, en el `FlyoutFooter`) revisa a mano. La versión instalada es `ApplicationDisplayVersion` del `.csproj`.
- **El diente avisa de citas nuevas.** MainPage revisa cada 2 minutos `GET /citas/nuevas` (conteo e id mayor). Si hay citas con id mayor que la última vista, el diente 🦷 se ilumina en dorado con el conteo. Tocar el diente (o abrir Citas) las marca como vistas. La primera vez no avisa de lo que ya existe, y una cita creada desde el mismo teléfono no enciende el aviso. Solo funciona con la app abierta; con la app cerrada haría falta notificación push.
- **El menú navega igual que los botones.** Los MenuItems de AppShell usan navegación relativa (`GoToAsync("CitasPage")`), igual que los botones de MainPage, y cierran el menú antes de navegar (en Android, navegar con el menú abierto cerraba la app).

## Configuración del API

La URL base está en `Service/ApiService.cs`:

| Dónde corre la app | URL base |
| --- | --- |
| Windows / macOS / simulador iOS | `https://localhost:65350/` |
| Emulador Android | `http://10.0.2.2:5000/` (el API debe escuchar en `http://0.0.0.0:5000`) |
| Dispositivo físico | `ApiService.BaseUrlOverride` con la IP de tu PC + puerto 5000 abierto en el firewall (o la URL pública del reenvío de puertos de VS Code) |

En desarrollo se usa HTTP en Android para no pelear con el certificado autofirmado de HTTPS. En producción, cambia a `https://tu-dominio/`.

## Publicar el APK (Android)

La app es .NET 11 (`net11.0-android`): compila con el SDK de .NET 11 (11.0.100) y Visual Studio 2026. Paquete `com.consultoriodental.app` (`ApplicationId` en el `.csproj`).

1. En Visual Studio: clic derecho en el proyecto → Publish → **Ad Hoc** (el AAB es solo para Play Store, no se instala directo) → crea o elige la clave de firma (`.keystore`, guarda su contraseña: sin ella no se puede firmar una actualización).
2. El APK firmado (`-Signed.apk`) queda en `bin\Release\net11.0-android\publish\`. El APK sin `-Signed` no está firmado y no se instala. Renombrarlo no afecta la firma: se sube con el nombre `com.consultoriodental.app.apk`.
3. Súbelo como archivo a un **Release de GitHub** (no al repo: `*.apk` y `*.aab` están en el `.gitignore`). La URL `releases/latest/download/com.consultoriodental.app.apk` siempre apunta al APK de la última versión: es la que va en `appsettings.json` → `"Actualizacion:UrlApk"`.
4. Para publicar una versión nueva: sube `ApplicationDisplayVersion` en el `.csproj`, genera el APK, súbelo a un release nuevo con el mismo nombre de archivo y pon la misma versión en `"Actualizacion:Version"` del API.

Si en el teléfono ya estaba la app instalada desde Visual Studio (clave de depuración), el APK firmado no se instala encima (las firmas no coinciden): desinstala la app primero.

## Cómo correrlo

1. Levanta el API (ver `../ConsultorioDental.Api/README.md`) y verifica en Swagger `GET /citas/hoy`.
2. Abre la solución de `Maui-ClinicaDental` en Visual Studio, ponla como proyecto de inicio.
3. Corre en Windows o en el emulador Android. Para probar sin el API, la app muestra los datos de ejemplo con el aviso amarillo.
4. En un teléfono físico: instala el APK firmado y apunta la app al API por la IP de tu PC o por la URL pública del reenvío de puertos de VS Code.

## Pendiente (de este proyecto)

- Datos reales del consultorio en el comprobante (se configuran en el API, sección `"Consultorio"` de `appsettings.json`).
- Captura de la pantalla principal para el README raíz.
- Publicar la versión nueva del APK (subir `ApplicationDisplayVersion` y cortar la release).
