// Service/SeleccionDientes.cs — Dientes elegidos para una cita (2026-12-03).
// En NuevaCitaPage se tocan los dientes en el odontograma y se vuelve
// con la selección. Shell no devuelve valores al navegar atrás, así
// que la selección viaja en este estado compartido (igual que
// AvisosCitas guarda el último id visto en Preferences, pero aquí
// basta con memoria: la selección vive solo mientras se crea la cita).
//
// Reglas: la selección pertenece a un paciente; si cambia el
// paciente, se limpia. Al guardar la cita, NuevaCitaPage la limpia.

namespace Maui_ClinicaDental.Service;

public static class SeleccionDientes
{
    public static int PacienteId { get; private set; }
    public static List<int> Dientes { get; private set; } = new();

    public static bool HaySeleccion => Dientes.Count > 0;

    public static void Establecer(int pacienteId, IEnumerable<int> dientes)
    {
        PacienteId = pacienteId;
        Dientes = dientes.Distinct().OrderBy(n => n).ToList();
    }

    public static void Limpiar()
    {
        PacienteId = 0;
        Dientes = new List<int>();
    }
}
