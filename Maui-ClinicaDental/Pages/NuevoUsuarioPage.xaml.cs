using Maui_ClinicaDental.Models;
using Maui_ClinicaDental.Service;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Maui_ClinicaDental.Pages;

// NuevoUsuarioPage — formulario para crear un usuario (2026-11-20).
// Solo la abre un Admin, desde UsuariosPage. El usuario nuevo debe
// cambiar su contraseña en cuanto entre (POST /auth/cambiar-password).
public partial class NuevoUsuarioPage : ContentPage
{
    public NuevoUsuarioPage()
    {
        InitializeComponent();
        BindingContext = new NuevoUsuarioViewModel();
    }
}

public class NuevoUsuarioViewModel : INotifyPropertyChanged
{
    private readonly ApiService _api;
    public event PropertyChangedEventHandler? PropertyChanged;

    public List<string> Roles { get; } = ["Admin", "Recepcionista", "Dentista"];

    // 2026-12-03 (dentista): el usuario Dentista va ligado a un
    // dentista del catálogo; sin ese vínculo no ve sus citas.
    public ObservableCollection<DentistaDto> Dentistas { get; } = [];

    private DentistaDto? _dentistaSeleccionado;
    public DentistaDto? DentistaSeleccionado
    {
        get => _dentistaSeleccionado;
        set { _dentistaSeleccionado = value; OnPropertyChanged(); }
    }

    public bool MuestraDentista => Rol == "Dentista";

    private string _nombreUsuario = string.Empty;
    public string NombreUsuario
    {
        get => _nombreUsuario;
        set { _nombreUsuario = value; OnPropertyChanged(); }
    }

    private string _password = string.Empty;
    public string Password
    {
        get => _password;
        set { _password = value; OnPropertyChanged(); }
    }

    private string _rol = "Recepcionista";
    public string Rol
    {
        get => _rol;
        set { _rol = value; OnPropertyChanged(); OnPropertyChanged(nameof(MuestraDentista)); }
    }

    private string _mensajeError = string.Empty;
    public string MensajeError
    {
        get => _mensajeError;
        set { _mensajeError = value; OnPropertyChanged(); OnPropertyChanged(nameof(TieneError)); }
    }

    public bool TieneError => !string.IsNullOrWhiteSpace(MensajeError);
    // 2026-11-25 (loading): true mientras se valida el acceso al API. El botón Guardar se bloquea mientras carga.
    private bool _estaCargando;
    public bool EstaCargando
    {
        get => _estaCargando;
        private set { _estaCargando = value; OnPropertyChanged(); OnPropertyChanged(nameof(PuedeGuardar)); }
    }
    public bool PuedeGuardar => !EstaCargando;

    public ICommand GuardarCommand { get; }
    public ICommand CancelarCommand { get; }

    public NuevoUsuarioViewModel(ApiService? api = null)
    {
        _api = api ?? new ApiService();
        GuardarCommand = new Command(async () => await GuardarAsync());
        CancelarCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
        _ = CargarDentistasAsync();
    }

    private async Task CargarDentistasAsync()
    {
        var dentistas = await _api.GetDentistasAsync();
        if (dentistas is null) return;
        foreach (var d in dentistas)
            Dentistas.Add(d);
    }

    private async Task GuardarAsync()
    {
        using var _ = CargandoScope.Activar(v => EstaCargando = v);
        MensajeError = string.Empty;

        if (string.IsNullOrWhiteSpace(NombreUsuario))
        {
            MensajeError = "El nombre de usuario es obligatorio.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Password) || Password.Length < 8)
        {
            MensajeError = "La contraseña debe tener al menos 8 caracteres.";
            return;
        }

        if (Rol != "Admin" && Rol != "Recepcionista" && Rol != "Dentista")
        {
            MensajeError = "Elige un rol: Admin, Recepcionista o Dentista.";
            return;
        }

        if (Rol == "Dentista" && DentistaSeleccionado is null)
        {
            MensajeError = "Elige a qué dentista va ligado este usuario.";
            return;
        }

        var (ok, error) = await _api.CrearUsuarioAsync(NombreUsuario.Trim(), Password, Rol, DentistaSeleccionado?.DentistaId);
        if (!ok)
        {
            MensajeError = error ?? "El servidor no creó el usuario.";
            return;
        }

        await Shell.Current.DisplayAlertAsync(
            "Usuario creado",
            $"{NombreUsuario.Trim()} ({Rol}). Dile que cambie su contraseña en cuanto entre.",
            "OK");
        await Shell.Current.GoToAsync("..");
    }

    private void OnPropertyChanged([CallerMemberName] string? nombre = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
}
