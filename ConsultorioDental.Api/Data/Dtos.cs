// Dtos.cs — Contratos JSON del API (lo que ve la app MAUI)
// ASP.NET Core serializa en camelCase por defecto, así que estos
// nombres en PascalCase llegan como pacienteId, nombre, etc.,
// que es justo lo que ApiModels.cs espera en MAUI.

// Lo que el API devuelve:
namespace ConsultorioDental.Api.Data;

public record PacienteDto(int PacienteId, string Nombre, string Apellido, DateTime? FechaNacimiento, string? Telefono, string? Email, string? Direccion, string? AlertasMedicas = null, string? Enfermedades = null, string? Medicamentos = null);
public record DentistaDto(int DentistaId, string Nombre, string Apellido, string Especialidad, string? Telefono, string? Email);
public record TratamientoDto(int TratamientoId, string Nombre, string? Descripcion, decimal Precio, int DuracionMinutos);
public record CitaDto(int CitaId, int PacienteId, int DentistaId, string PacienteNombre, string DentistaNombre, DateTime FechaHora, int DuracionMinutos, string Estado, string Tratamiento, string? Motivo, string? Notas, int? TratamientoId = null, List<int>? Dientes = null);
public record PagoDto(int PagoId, int CitaId, decimal Monto, DateTime FechaPago, string MetodoPago, string Estado, string PacienteNombre, string Tratamiento, DateTime? FechaCita, int PacienteId = 0);
// Comprobante para imprimir: todo lo que lleva el recibo en un solo objeto.
// Los 4 datos del consultorio vienen de appsettings.json, sección "Consultorio",
// para que se cambien en un solo lugar y lleguen igual a la app y al HTML impreso.
public record ComprobanteDto(int PagoId, int CitaId, string Folio, string PacienteNombre, string DentistaNombre, string Tratamiento, DateTime FechaCita, int DuracionMinutos, string EstadoCita, decimal Monto, string MetodoPago, string EstadoPago, DateTime FechaPago, string ConsultorioNombre = "Consultorio Dental", string ConsultorioDireccion = "", string ConsultorioTelefono = "", string ConsultorioEmail = "");

// Lo que la app envía al crear (coincide con NuevaCitaRequest y
// NuevoPacienteRequest de MAUI):
public record CrearPacienteDto(string Nombre, string Apellido, DateTime? FechaNacimiento, string? Telefono, string? Email, string? Direccion, string? AlertasMedicas = null, string? Enfermedades = null, string? Medicamentos = null);
public record CrearDentistaDto(string Nombre, string Apellido, string Especialidad, string? Telefono, string? Email);
public record CrearTratamientoDto(string Nombre, string? Descripcion, decimal Precio, int DuracionMinutos);
public record CrearCitaDto(int PacienteId, int DentistaId, DateTime FechaHora, int DuracionMinutos, string Estado, string? Motivo, string? Notas, int? TratamientoId, List<int>? Dientes = null);
public record CrearPagoDto(int CitaId, decimal Monto, string MetodoPago, string? Estado);
public record CambiarEstadoDto(string Estado);

// Lo que la app envía al editar (PUT /api/{entidad}/{id}).
// Tienen los mismos campos que los Crear*, para que el formulario
// de edición reutilice las mismas validaciones del servidor.
public record ActualizarPacienteDto(string Nombre, string Apellido, DateTime? FechaNacimiento, string? Telefono, string? Email, string? Direccion, string? AlertasMedicas = null, string? Enfermedades = null, string? Medicamentos = null);
public record ActualizarDentistaDto(string Nombre, string Apellido, string Especialidad, string? Telefono, string? Email);
public record ActualizarTratamientoDto(string Nombre, string? Descripcion, decimal Precio, int DuracionMinutos);
// En ActualizarCitaDto, TratamientoId es opcional: si viene, se
// reemplaza el tratamiento de la cita por ese (al precio del
// catálogo en ese momento); si no viene, el tratamiento queda igual.
public record ActualizarCitaDto(int PacienteId, int DentistaId, DateTime FechaHora, int DuracionMinutos, string Estado, string? Motivo, string? Notas, int? TratamientoId, List<int>? Dientes = null);

// Ficha clínica (2026-12-03): la historia del paciente en una
// sola llamada. Tratamientos: sus citas con el tratamiento, el
// precio y lo pagado de cada una. DientesConEstado: los dientes
// del odontograma que no están Sanos. Los totales suman el precio
// de los tratamientos de todas sus citas; Pendiente es Total
// menos lo Pagado (nunca negativo).
public record TratamientoRealizadoDto(int CitaId, DateTime FechaHora, string DentistaNombre, string Tratamiento, decimal Precio, string Estado, decimal Pagado, List<int> Dientes);
public record FichaClinicaDto(int PacienteId, string NombreCompleto, DateTime? FechaNacimiento, string? Telefono, string? Email, string? Direccion, string? AlertasMedicas, string? Enfermedades, string? Medicamentos, List<OdontogramaDto> DientesConEstado, List<TratamientoRealizadoDto> Tratamientos, decimal Total, decimal TotalPagado, decimal TotalPendiente);


// Estado y reporte de citas y pagos, para los endpoints de ReportesController.
public record EstadoCantidadDto(string Estado, int Cantidad);
public record ResumenReporteDto(decimal TotalCobrado, int CantidadPagos, decimal PromedioPorPago, int TotalCitas, List<EstadoCantidadDto> CitasPorEstado);
public record CobroPorDiaDto(DateTime Fecha, decimal Total, int CantidadPagos);
public record TratamientoUsoDto(int TratamientoId, string Nombre, int Veces, decimal TotalCobrado);
public record CitasPorDentistaDto(int DentistaId, string DentistaNombre, int TotalCitas, int Completadas, int Canceladas);

// Login de administrador (2026-11-20).
public record LoginDto(string NombreUsuario, string Password);
public record LoginRespuestaDto(string Token, string NombreUsuario, string Rol, DateTime Expiracion);
public record CambiarPasswordDto(string PasswordActual, string PasswordNuevo);
public record CrearUsuarioDto(string NombreUsuario, string Password, string Rol, int? DentistaId = null);
public record UsuarioDto(int UsuarioId, string NombreUsuario, string Rol, bool Activo, int? DentistaId = null, string? DentistaNombre = null);

// Odontograma (2026-12-03): un registro por diente del paciente.
// NumeroDiente en numeración FDI (11-18, 21-28, 31-38, 41-48).
// Cara del diente (2026-12-03): una de las 5 caras de la corona
// (Oclusal, Mesial, Distal, Vestibular, Lingual) con su estado.
public record CaraDto(string Cara, string Estado);
public record OdontogramaDto(int OdontogramaId, int PacienteId, int NumeroDiente, string Estado, string? Notas, DateTime FechaActualizacion, List<CaraDto>? Caras = null, string? EstadoTratamiento = null);
public record ActualizarDienteDto(int PacienteId, int NumeroDiente, string Estado, string? Notas);
public record ActualizarCaraDto(int PacienteId, int NumeroDiente, string Cara, string Estado, string? Notas = null);
public record CambiarEstadoUsuarioDto(bool Activo);
public record RestablecerPasswordDto(string PasswordNuevo);
public record BitacoraDto(int BitacoraId, DateTime FechaHora, int UsuarioId, string UsuarioNombre, string Accion, string Entidad, int EntidadId, string Detalle);

// Actualización por APK y aviso de citas nuevas (2026-11-25).
public record VersionAppDto(string Version, string UrlApk, string? Notas);
public record NuevasCitasDto(int Cantidad, int UltimoId);
