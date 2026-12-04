// Service/ZonaHoraria.cs — Hora del consultorio (2026-12-03).
// El API guarda las citas en hora local de México (UTC-6) y
// calcula "hoy" con HoyEnMexico(), pero la app armaba la fecha y
// hora con el reloj del dispositivo: si el emulador o el teléfono
// está en otra zona (el emulador suele arrancar en UTC), la cita
// se guardaba con la hora del dispositivo, no con la de México.
// Desde aquí, todo lo de citas se hace en hora de México, sin
// importar la zona del dispositivo.
//
// Windows usa "Central Standard Time"; Android/iOS/macOS usan el
// nombre IANA "America/Mexico_City" (igual que el API).

namespace Maui_ClinicaDental.Service;

public static class ZonaHoraria
{
    public static readonly TimeZoneInfo Mexico = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Central Standard Time" : "America/Mexico_City");

    // La hora actual en el consultorio (UTC-6).
    public static DateTime AhoraEnMexico() =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Mexico);

    // La fecha de hoy en el consultorio (sin hora).
    public static DateTime HoyEnMexico() => AhoraEnMexico().Date;

    // Convierte una fecha+hora del reloj del dispositivo a hora de
    // México. Si el dispositivo ya está en UTC-6, no cambia nada.
    // La fecha que llega del DatePicker es Unspecified: se toma
    // como hora del dispositivo (TimeZoneInfo.Local).
    public static DateTime AFechaMexico(DateTime fechaHoraLocal) =>
        TimeZoneInfo.ConvertTime(fechaHoraLocal, TimeZoneInfo.Local, Mexico);
}
