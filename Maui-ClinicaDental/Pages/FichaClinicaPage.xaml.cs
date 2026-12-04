// FichaClinicaPage.xaml.cs — Ficha clínica del paciente (.NET MAUI)
// 2026-12-03: la historia del paciente en una sola pantalla: sus
// datos, su historia médica (alertas, enfermedades, medicamentos),
// los dientes del odontograma que no están Sanos y sus tratamientos
// realizados, con su precio y lo pagado de cada uno. Sin datos de
// ejemplo: si el API no responde, se muestra el aviso.

using Maui_ClinicaDental.Models;
using Maui_ClinicaDental.Service;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Maui_ClinicaDental.Pages;

[QueryProperty(nameof(PacienteIdQuery), "pacienteId")]
[QueryProperty(nameof(PacienteNombreQuery), "pacienteNombre")]
public partial class FichaClinicaPage : ContentPage
{
    public FichaClinicaPage()
    {
        InitializeComponent();
        ViewModel = new FichaClinicaViewModel();
        BindingContext = ViewModel;
    }

    public FichaClinicaViewModel ViewModel { get; }

    public string? PacienteIdQuery
    {
        set
        {
            if (int.TryParse(value, out var id))
                ViewModel.PacienteId = id;
        }
    }

    public string? PacienteNombreQuery
    {
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
                ViewModel.PacienteNombre = Uri.UnescapeDataString(value);
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.CargarDesdeApiAsync();
    }
}

// Una cara del odontograma que no está Sana, para la ficha
// (2026-12-03: una ficha por cara, no por diente).
public class DienteFichaItem
{
    public required int NumeroDiente { get; init; }
    public required string Cara { get; init; }
    public required string Estado { get; init; }
    public string Texto => $"{NumeroDiente} · {Cara}: {Estado}";
    public string ColorFondo => Estado switch
    {
        "Caries" => "#F6C6C6",
        "Obturado" => "#C7DDF5",
        "Corona" => "#E3D4F5",
        "Endodoncia" => "#FBE3C2",
        "Ausente" => "#D9D9D9",
        "Implante" => "#C9E8C9",
        "Fracturado" => "#F9F0A8",
        _ => "#FFFFFF",
    };
}

// Un tratamiento realizado (una cita con su tratamiento).
public class TratamientoFichaItem
{
    public required int CitaId { get; init; }
    public required DateTime FechaHora { get; init; }
    public required string DentistaNombre { get; init; }
    public required string Tratamiento { get; init; }
    public required decimal Precio { get; init; }
    public required string Estado { get; init; }
    public required decimal Pagado { get; init; }
    public required List<int> Dientes { get; init; }

    public string FechaDentista => $"{FechaHora:dd/MM/yyyy HH:mm} · {DentistaNombre}";
    public bool HayDientes => Dientes.Count > 0;
    public string DientesTexto => HayDientes
        ? $"Dientes: {string.Join(", ", Dientes)}"
        : string.Empty;
    public string PrecioTexto => $"${Precio:0.00}";
    public string PagadoTexto => Pagado >= Precio
        ? "Pagado"
        : Pagado > 0
            ? $"Pagado ${Pagado:0.00} de ${Precio:0.00}"
            : $"Pendiente ${Precio:0.00}";
    public string PagadoColor => Pagado >= Precio ? "#0E7C7B" : "#B3261E";
    public string EstadoColor => Estado switch
    {
        "Confirmada" => "#0E7C7B",
        "Completada" => "#0F3556",
        "Cancelada" => "#B3261E",
        "NoAsistio" => "#8A6D00",
        _ => "#0F3556", // Programada
    };
}

public class FichaClinicaViewModel : INotifyPropertyChanged
{
    private readonly ApiService _api;
    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<DienteFichaItem> DientesConEstado { get; } = [];
    public ObservableCollection<TratamientoFichaItem> Tratamientos { get; } = [];

    private int _pacienteId;
    public int PacienteId
    {
        get => _pacienteId;
        set { _pacienteId = value; OnPropertyChanged(); }
    }

    private string _pacienteNombre = string.Empty;
    public string PacienteNombre
    {
        get => _pacienteNombre;
        set { _pacienteNombre = value; OnPropertyChanged(); }
    }

    private FichaClinicaDto? _ficha;
    public FichaClinicaDto? Ficha
    {
        get => _ficha;
        private set
        {
            _ficha = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(NombreCompleto));
            OnPropertyChanged(nameof(DatosContacto));
            OnPropertyChanged(nameof(AlertasMedicasTexto));
            OnPropertyChanged(nameof(EnfermedadesTexto));
            OnPropertyChanged(nameof(MedicamentosTexto));
            OnPropertyChanged(nameof(HayDientesConEstado));
            OnPropertyChanged(nameof(TotalTexto));
            OnPropertyChanged(nameof(TotalPagadoTexto));
            OnPropertyChanged(nameof(TotalPendienteTexto));
            OnPropertyChanged(nameof(SinTratamientos));
            OnPropertyChanged(nameof(SinTratamientosTexto));
        }
    }

    public string NombreCompleto => Ficha?.NombreCompleto ?? PacienteNombre;

    public string DatosContacto
    {
        get
        {
            if (Ficha is null)
                return string.Empty;
            var partes = new List<string>();
            if (Ficha.FechaNacimiento.HasValue)
            {
                var hoy = DateTime.Today;
                var edad = hoy.Year - Ficha.FechaNacimiento.Value.Year;
                if (Ficha.FechaNacimiento.Value.Date > hoy.AddYears(-edad))
                    edad--;
                partes.Add($"{edad} años");
            }
            if (!string.IsNullOrWhiteSpace(Ficha.Telefono))
                partes.Add(Ficha.Telefono);
            if (!string.IsNullOrWhiteSpace(Ficha.Email))
                partes.Add(Ficha.Email);
            return string.Join(" · ", partes);
        }
    }

    public string AlertasMedicasTexto => string.IsNullOrWhiteSpace(Ficha?.AlertasMedicas)
        ? "Sin alertas registradas." : Ficha.AlertasMedicas;
    public string EnfermedadesTexto => string.IsNullOrWhiteSpace(Ficha?.Enfermedades)
        ? "Sin enfermedades registradas." : Ficha.Enfermedades;
    public string MedicamentosTexto => string.IsNullOrWhiteSpace(Ficha?.Medicamentos)
        ? "Sin medicamentos registrados." : Ficha.Medicamentos;

    public bool HayDientesConEstado => DientesConEstado.Count > 0;

    public string TotalTexto => $"${Ficha?.Total ?? 0m:0.00}";
    public string TotalPagadoTexto => $"${Ficha?.TotalPagado ?? 0m:0.00}";
    public string TotalPendienteTexto => $"${Ficha?.TotalPendiente ?? 0m:0.00}";

    public bool SinTratamientos => Ficha is not null && Tratamientos.Count == 0;
    public string SinTratamientosTexto => "Sin tratamientos registrados todavía.";

    private string _avisoApi = string.Empty;
    public string AvisoApi
    {
        get => _avisoApi;
        set { _avisoApi = value; OnPropertyChanged(); OnPropertyChanged(nameof(TieneAviso)); }
    }
    public bool TieneAviso => !string.IsNullOrWhiteSpace(AvisoApi);

    // 2026-11-25 (loading): true mientras carga del API.
    private bool _estaCargando;
    public bool EstaCargando
    {
        get => _estaCargando;
        private set { _estaCargando = value; OnPropertyChanged(); }
    }

    public ICommand VerOdontogramaCommand { get; }
    public ICommand EditarDatosCommand { get; }

    public FichaClinicaViewModel(ApiService? api = null)
    {
        _api = api ?? new ApiService();
        VerOdontogramaCommand = new Command(async () => await Shell.Current.GoToAsync(
            $"{nameof(OdontogramaPage)}?pacienteId={PacienteId}" +
            $"&pacienteNombre={Uri.EscapeDataString(NombreCompleto)}"));
        EditarDatosCommand = new Command(async () => await Shell.Current.GoToAsync(
            $"{nameof(NuevoPacientePage)}?pacienteId={PacienteId}"));
    }

    public async Task CargarDesdeApiAsync()
    {
        if (PacienteId <= 0)
            return;

        using var _ = CargandoScope.Activar(v => EstaCargando = v);
        AvisoApi = string.Empty;
        var ficha = await _api.GetFichaClinicaAsync(PacienteId);
        if (ficha is null)
        {
            AvisoApi = "Sin conexión al API, no se pudo cargar la ficha clínica.";
            return;
        }

        Ficha = ficha;
        DientesConEstado.Clear();
        // 2026-12-03 (caras): una ficha por cara no Sana
        // ("16 · Oclusal: Caries"), no una por diente.
        foreach (var d in ficha.DientesConEstado)
            foreach (var cara in d.Caras ?? [])
                if (cara.Estado != "Sano")
                    DientesConEstado.Add(new DienteFichaItem { NumeroDiente = d.NumeroDiente, Cara = cara.Cara, Estado = cara.Estado });
        Tratamientos.Clear();
        foreach (var t in ficha.Tratamientos)
            Tratamientos.Add(new TratamientoFichaItem
            {
                CitaId = t.CitaId,
                FechaHora = t.FechaHora,
                DentistaNombre = t.DentistaNombre,
                Tratamiento = t.Tratamiento,
                Precio = t.Precio,
                Estado = t.Estado,
                Pagado = t.Pagado,
                Dientes = t.Dientes
            });
        OnPropertyChanged(nameof(HayDientesConEstado));
        OnPropertyChanged(nameof(SinTratamientos));
    }

    private void OnPropertyChanged([CallerMemberName] string? nombre = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
}
