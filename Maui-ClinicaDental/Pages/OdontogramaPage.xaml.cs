// OdontogramaPage.xaml.cs — Odontograma del paciente (.NET MAUI)
// 2026-12-03 (caras): cada diente se dibuja con su forma
// (incisivo, canino, premolar, molar) y su corona dividida en 5
// caras (Oclusal, Mesial, Distal, Vestibular, Lingual), cada una
// con su propio estado. Se toca un diente, se elige la cara y su
// estado, y se guarda con PUT /odontograma/cara. "Todo el diente"
// pone las 5 caras en el mismo estado (PUT /odontograma). Los
// dientes sin registro se muestran como Sano. Sin datos de
// ejemplo: si el API no responde, la cuadrícula queda vacía con
// el aviso.

using Maui_ClinicaDental.Models;
using Maui_ClinicaDental.Service;
using Microsoft.Maui.Controls.Shapes;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Maui_ClinicaDental.Pages;

[QueryProperty(nameof(PacienteIdQuery), "pacienteId")]
[QueryProperty(nameof(PacienteNombreQuery), "pacienteNombre")]
[QueryProperty(nameof(ModoQuery), "modo")]
public partial class OdontogramaPage : ContentPage
{
    public OdontogramaPage()
    {
        InitializeComponent();
        ViewModel = new OdontogramaViewModel();
        BindingContext = ViewModel;
    }

    public OdontogramaViewModel ViewModel { get; }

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

    // 2026-12-03 (selección para cita): modo=seleccion abre la
    // página para elegir los dientes de la cita; sin el parámetro
    // (o modo=edicion) se edita el estado de cada diente.
    public string? ModoQuery
    {
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
                ViewModel.Modo = value;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.CargarDesdeApiAsync();
    }
}

// Una cara de la corona: Oclusal, Mesial, Distal, Vestibular o
// Lingual. Su color depende de su estado.
public class CaraItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public required string Nombre { get; init; }

    private string _estado = "Sano";
    public string Estado
    {
        get => _estado;
        set { _estado = value; OnPropertyChanged(); OnPropertyChanged(nameof(Color)); }
    }

    public string Color => DienteItem.ColorPorEstado(Estado);

    private void OnPropertyChanged([CallerMemberName] string? nombre = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
}

// Un botón del editor para elegir qué cara se está editando.
public class CaraEditorItem
{
    public required string Nombre { get; init; }
    public required string Texto { get; init; }
    public required bool EstaSeleccionada { get; init; }
    public required Action<string> AlElegir { get; init; }

    public string ColorFondo => EstaSeleccionada ? "#0E7C7B" : "White";
    public string ColorTexto => EstaSeleccionada ? "White" : "#0F3556";

    private ICommand? _elegirCommand;
    public ICommand ElegirCommand => _elegirCommand ??= new Command(() => AlElegir(Nombre));
}

// Un diente del odontograma. El dibujo depende de su tipo y su
// corona se divide en 5 caras, cada una con su color.
public class DienteItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public required int NumeroDiente { get; init; }

    // Las 5 caras, siempre en el orden Oclusal, Mesial, Distal,
    // Vestibular, Lingual.
    public List<CaraItem> Caras { get; init; } = [];

    private string _estado = "Sano";
    public string Estado
    {
        get => _estado;
        set { _estado = value; OnPropertyChanged(); OnPropertyChanged(nameof(ColorDiente)); }
    }

    private string? _notas;
    public string? Notas
    {
        get => _notas;
        set { _notas = value; OnPropertyChanged(); }
    }

    // 2026-12-04 (puntos dorado/plateado): el estado del
    // tratamiento del diente, lo dice el API: "Atendido" si el
    // tratamiento ya se hizo, "Pendiente" si está programado o
    // hace falta, null si no hay nada. El punto es dorado para
    // atendido y plateado para pendiente.
    private string? _estadoTratamiento;
    public string? EstadoTratamiento
    {
        get => _estadoTratamiento;
        set { _estadoTratamiento = value; OnPropertyChanged(); OnPropertyChanged(nameof(MostrarPunto)); OnPropertyChanged(nameof(ColorPunto)); }
    }

    public bool MostrarPunto => !string.IsNullOrWhiteSpace(EstadoTratamiento);
    // 2026-12-04 (punto oscuro): el plateado era #C0C0C0 y en la
    // celda blanca casi no se veía (probado en Android físico).
    // Ahora es gris acero #6E7B8A, oscuro para que se lea, y
    // sigue siendo gris frente al dorado #E6A817.
    public string ColorPunto => EstadoTratamiento == "Atendido" ? "#E6A817" : "#6E7B8A";

    private bool _seleccionado;
    public bool Seleccionado
    {
        get => _seleccionado;
        set { _seleccionado = value; OnPropertyChanged(); OnPropertyChanged(nameof(ColorBorde)); OnPropertyChanged(nameof(GrosorBorde)); OnPropertyChanged(nameof(ColorFondo)); }
    }

    // 2026-12-03 (selección para cita): el diente está marcado
    // para recibir tratamiento en la cita que se está creando.
    private bool _enSeleccion;
    public bool EnSeleccion
    {
        get => _enSeleccion;
        set { _enSeleccion = value; OnPropertyChanged(); OnPropertyChanged(nameof(ColorBorde)); OnPropertyChanged(nameof(GrosorBorde)); OnPropertyChanged(nameof(ColorFondo)); }
    }

    // 2026-12-03 (fondo al seleccionar): el fondo de la celda
    // cambia para identificar el diente con el que se trabaja:
    // azul claro al seleccionarlo para editar, verde claro cuando
    // está marcado para la cita; blanco en el resto. El borde ya
    // cambiaba, pero el fondo es lo que se ve a simple vista.
    public string ColorFondo => EnSeleccion ? "#C9E8C9" : Seleccionado ? "#D6EAF8" : "#FFFFFF";

    // Color por estado, igual para el diente y para cada cara.
    public static string ColorPorEstado(string estado) => estado switch
    {
        "Caries" => "#F6C6C6",
        "Obturado" => "#C7DDF5",
        "Corona" => "#E3D4F5",
        "Endodoncia" => "#FBE3C2",
        "Ausente" => "#D9D9D9",
        "Implante" => "#C9E8C9",
        "Fracturado" => "#F9F0A8",
        _ => "#FFFFFF", // Sano
    };

    // El color del dibujo del diente es el de su Estado resumen.
    public string ColorDiente => ColorPorEstado(Estado);

    public string ColorBorde => EnSeleccion ? "#0E7C7B" : Seleccionado ? "#0F3556" : "#D6DEE5";
    public int GrosorBorde => EnSeleccion || Seleccionado ? 4 : 2;

    // Tipo por numeración FDI: 1-2 incisivos, 3 caninos,
    // 4-5 premolares, 6-8 molares (en cada cuadrante).
    public string TipoDiente => (NumeroDiente % 10) switch
    {
        1 or 2 => "Incisivo",
        3 => "Canino",
        4 or 5 => "Premolar",
        _ => "Molar",
    };

    // Dibujo del diente (Path, 40x56): corona abajo y raíces
    // arriba (orientación superior). Los inferiores se voltean
    // con EscalaVertical. Son aproximaciones, no anatomía exacta.
    // 2026-12-04 (rendimiento, 3): las geometrías se interpretan
    // UNA vez y se comparten entre los 32 dientes. Antes cada
    // Path interpretaba su cadena Data por separado: 160
    // interpretaciones en el hilo de la UI al cargar la página.
    // Es la misma conversión que hace el XAML con los literales
    // (PathGeometryConverter), pero una sola vez por forma.
    private static readonly PathGeometryConverter _convertidorGeometria = new();
    private static Geometry GeometriaDesdeTexto(string texto)
        => (Geometry)_convertidorGeometria.ConvertFrom(texto)!;

    private static readonly Geometry _geometriaIncisivo = GeometriaDesdeTexto("M8,30 L8,44 Q8,50 14,50 L26,50 Q32,50 32,44 L32,30 Q32,27 28,27 L12,27 Q8,27 8,30 Z M15,28 L17,6 Q18,2 20,2 Q22,2 23,6 L25,28 Z");
    private static readonly Geometry _geometriaCanino = GeometriaDesdeTexto("M8,34 L20,25 L32,34 L32,44 Q32,50 26,50 L14,50 Q8,50 8,44 Z M16,30 L18,5 Q19,2 20,2 Q21,2 22,5 L24,30 Z");
    private static readonly Geometry _geometriaPremolar = GeometriaDesdeTexto("M8,34 Q8,27 14,27 L17,30 L20,26 L23,30 L26,27 Q32,27 32,34 L32,44 Q32,50 26,50 L14,50 Q8,50 8,44 Z M15,30 L17,8 Q18,3 20,3 Q22,3 23,8 L25,30 Z");
    private static readonly Geometry _geometriaMolar = GeometriaDesdeTexto("M5,36 Q5,28 11,28 L14,31 L17,28 L20,31 L23,28 L26,31 L29,28 Q35,28 35,36 L35,44 Q35,50 29,50 L11,50 Q5,50 5,44 Z M11,32 L13,8 Q14,3 16,3 Q18,3 19,8 L19,32 Z M21,32 L21,8 Q22,3 24,3 Q26,3 27,8 L29,32 Z");

    private static readonly Geometry _sectorSuperior = GeometriaDesdeTexto("M6.56,6.56 A19,19 0 0 1 33.44,6.56 L25.66,14.34 A8,8 0 0 0 14.34,14.34 Z");
    private static readonly Geometry _sectorDerecha = GeometriaDesdeTexto("M33.44,6.56 A19,19 0 0 1 33.44,33.44 L25.66,25.66 A8,8 0 0 0 25.66,14.34 Z");
    private static readonly Geometry _sectorInferior = GeometriaDesdeTexto("M33.44,33.44 A19,19 0 0 1 6.56,33.44 L14.34,25.66 A8,8 0 0 0 25.66,25.66 Z");
    private static readonly Geometry _sectorIzquierda = GeometriaDesdeTexto("M6.56,33.44 A19,19 0 0 1 6.56,6.56 L14.34,14.34 A8,8 0 0 0 14.34,25.66 Z");

    public Geometry GeometriaDiente => TipoDiente switch
    {
        "Incisivo" => _geometriaIncisivo,
        "Canino" => _geometriaCanino,
        "Premolar" => _geometriaPremolar,
        _ => _geometriaMolar,
    };

    // Las 4 caras del círculo: la misma geometría para los 32
    // dientes, interpretada una sola vez.
    public Geometry GeometriaCaraSuperior => _sectorSuperior;
    public Geometry GeometriaCaraDerecha => _sectorDerecha;
    public Geometry GeometriaCaraInferior => _sectorInferior;
    public Geometry GeometriaCaraIzquierda => _sectorIzquierda;

    // Superior (11-28): 1. Inferior (31-48): -1 (el dibujo se
    // voltea: corona arriba, raíces abajo).
    public double EscalaVertical => NumeroDiente < 30 ? 1.0 : -1.0;

    // En vista frontal, el mesial queda a la derecha del dibujo
    // en los dientes 11-18 y 41-48, y a la izquierda en 21-28 y
    // 31-38 (el mesial siempre mira a la línea media).
    public bool MesialDerecha => NumeroDiente is >= 11 and <= 18 or >= 41 and <= 48;

    public string EstadoCara(string nombre)
        => Caras.FirstOrDefault(c => c.Nombre == nombre)?.Estado ?? "Sano";

    // Colores del círculo de caras: arriba Vestibular, abajo
    // Lingual, centro Oclusal, lados Mesial/Distal según el
    // diente.
    public string ColorCaraCentro => ColorPorEstado(EstadoCara("Oclusal"));
    public string ColorCaraSuperior => ColorPorEstado(EstadoCara("Vestibular"));
    public string ColorCaraInferior => ColorPorEstado(EstadoCara("Lingual"));
    public string ColorCaraIzquierda => ColorPorEstado(EstadoCara(MesialDerecha ? "Distal" : "Mesial"));
    public string ColorCaraDerecha => ColorPorEstado(EstadoCara(MesialDerecha ? "Mesial" : "Distal"));

    public void RefrescarCaras()
    {
        OnPropertyChanged(nameof(ColorCaraCentro));
        OnPropertyChanged(nameof(ColorCaraSuperior));
        OnPropertyChanged(nameof(ColorCaraInferior));
        OnPropertyChanged(nameof(ColorCaraIzquierda));
        OnPropertyChanged(nameof(ColorCaraDerecha));
    }

    public void ActualizarCaras(IEnumerable<CaraDto> caras)
    {
        foreach (var cara in caras)
        {
            var item = Caras.FirstOrDefault(c => c.Nombre == cara.Cara);
            if (item is not null)
                item.Estado = cara.Estado;
        }
        RefrescarCaras();
    }

    // Recalcula el Estado resumen del diente a partir de sus
    // caras (primera no Sana en el orden Oclusal, Mesial, Distal,
    // Vestibular, Lingual; Sano si las 5 están Sanas). Es el mismo
    // orden que usa el servidor.
    public void RecalcularEstado()
    {
        Estado = Caras.FirstOrDefault(c => c.Estado != "Sano")?.Estado ?? "Sano";
    }

    private void OnPropertyChanged([CallerMemberName] string? nombre = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
}

public class OdontogramaViewModel : INotifyPropertyChanged
{
    private readonly ApiService _api;
    public event PropertyChangedEventHandler? PropertyChanged;

    public List<string> Estados { get; } =
        ["Sano", "Caries", "Obturado", "Corona", "Endodoncia", "Ausente", "Implante", "Fracturado"];

    public static readonly string[] NombresCaras =
        ["Oclusal", "Mesial", "Distal", "Vestibular", "Lingual"];

    public ObservableCollection<DienteItem> DientesSuperiores { get; } = [];
    public ObservableCollection<DienteItem> DientesInferiores { get; } = [];
    public ObservableCollection<CaraEditorItem> CarasEditor { get; } = [];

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

    private DienteItem? _dienteSeleccionado;
    public DienteItem? DienteSeleccionado
    {
        get => _dienteSeleccionado;
        private set
        {
            _dienteSeleccionado = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HayDienteSeleccionado));
            OnPropertyChanged(nameof(TituloDienteSeleccionado));
            OnPropertyChanged(nameof(MuestraEditor));
        }
    }

    public bool HayDienteSeleccionado => DienteSeleccionado is not null;
    public string TituloDienteSeleccionado =>
        DienteSeleccionado is null ? string.Empty : $"Diente {DienteSeleccionado.NumeroDiente}";

    // 2026-12-03 (selección para cita): modo=seleccion abre la
    // página para elegir los dientes de la cita; en cualquier otro
    // caso se edita el estado de cada diente.
    private string _modo = "edicion";
    public string Modo
    {
        get => _modo;
        set
        {
            _modo = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(EnModoSeleccion));
            OnPropertyChanged(nameof(EnModoEdicion));
            OnPropertyChanged(nameof(MuestraEditor));
        }
    }

    public bool EnModoSeleccion => Modo == "seleccion";
    public bool EnModoEdicion => !EnModoSeleccion;
    public bool MuestraEditor => EnModoEdicion && HayDienteSeleccionado;

    public string TextoSeleccion
    {
        get
        {
            var seleccionados = DientesSuperiores.Concat(DientesInferiores)
                .Where(d => d.EnSeleccion).Select(d => d.NumeroDiente).ToList();
            return seleccionados.Count == 0
                ? "Ningún diente seleccionado."
                : $"Dientes seleccionados: {string.Join(", ", seleccionados)}";
        }
    }

    public bool HaySeleccion => DientesSuperiores.Concat(DientesInferiores).Any(d => d.EnSeleccion);

    // La cara que se está editando del diente seleccionado.
    private string _caraSeleccionada = "Oclusal";
    public string CaraSeleccionada
    {
        get => _caraSeleccionada;
        set { _caraSeleccionada = value; OnPropertyChanged(); OnPropertyChanged(nameof(TituloCaraSeleccionada)); }
    }

    public string TituloCaraSeleccionada => $"Cara {CaraSeleccionada}";

    private string _estadoSeleccionado = "Sano";
    public string EstadoSeleccionado
    {
        get => _estadoSeleccionado;
        set { _estadoSeleccionado = value; OnPropertyChanged(); }
    }

    private string _notas = string.Empty;
    public string Notas
    {
        get => _notas;
        set { _notas = value; OnPropertyChanged(); }
    }

    private string _avisoApi = string.Empty;
    public string AvisoApi
    {
        get => _avisoApi;
        set { _avisoApi = value; OnPropertyChanged(); OnPropertyChanged(nameof(TieneAviso)); }
    }
    public bool TieneAviso => !string.IsNullOrWhiteSpace(AvisoApi);

    private string _mensajeError = string.Empty;
    public string MensajeError
    {
        get => _mensajeError;
        set { _mensajeError = value; OnPropertyChanged(); OnPropertyChanged(nameof(TieneError)); }
    }
    public bool TieneError => !string.IsNullOrWhiteSpace(MensajeError);

    private string _mensajeExito = string.Empty;
    public string MensajeExito
    {
        get => _mensajeExito;
        set { _mensajeExito = value; OnPropertyChanged(); OnPropertyChanged(nameof(TieneExito)); }
    }
    public bool TieneExito => !string.IsNullOrWhiteSpace(MensajeExito);

    // 2026-11-25 (loading): true mientras carga o guarda. El botón
    // Guardar se bloquea mientras carga.
    private bool _estaCargando;
    public bool EstaCargando
    {
        get => _estaCargando;
        private set { _estaCargando = value; OnPropertyChanged(); OnPropertyChanged(nameof(PuedeGuardar)); }
    }
    public bool PuedeGuardar => !EstaCargando;

    public ICommand SeleccionarDienteCommand { get; }
    public ICommand SeleccionarCaraCommand { get; }
    public ICommand GuardarCommand { get; }
    public ICommand GuardarTodoElDienteCommand { get; }
    public ICommand ConfirmarSeleccionCommand { get; }
    public ICommand LimpiarSeleccionCommand { get; }

    public OdontogramaViewModel(ApiService? api = null)
    {
        _api = api ?? new ApiService();
        SeleccionarDienteCommand = new Command<DienteItem>(SeleccionarDiente);
        SeleccionarCaraCommand = new Command<string>(SeleccionarCara);
        GuardarCommand = new Command(async () => await GuardarCaraAsync());
        GuardarTodoElDienteCommand = new Command(async () => await GuardarTodoElDienteAsync());
        ConfirmarSeleccionCommand = new Command(async () => await ConfirmarSeleccionAsync());
        LimpiarSeleccionCommand = new Command(LimpiarSeleccion);
    }

    public async Task CargarDesdeApiAsync()
    {
        if (PacienteId <= 0)
            return;

        using var _ = CargandoScope.Activar(v => EstaCargando = v);
        AvisoApi = string.Empty;
        var dientes = await _api.GetOdontogramaAsync(PacienteId);
        if (dientes is null)
        {
            AvisoApi = "Sin conexión al API, no se pudo cargar el odontograma.";
            return;
        }

        // 2026-12-04 (rendimiento): primero se arman los 32
        // dientes en listas temporales (sin tocar la pantalla) y
        // luego se agregan por tandas de 8, dejando respirar al
        // hilo de la UI entre tandas. Antes se agregaban los 32
        // de golpe: cada diente lleva ~7 formas (dibujo + 5 caras
        // + punto dorado) y medir/dibujar todo junto en Android
        // bloqueaba la pantalla varios segundos (ANR, "la
        // aplicación no está respondiendo"). Por tandas la página
        // se va llenando y nunca se congela.
        var superiores = new List<DienteItem>();
        var inferiores = new List<DienteItem>();
        foreach (var d in dientes)
        {
            var item = new DienteItem
            {
                NumeroDiente = d.NumeroDiente,
                Estado = d.Estado,
                Notas = d.Notas,
                EstadoTratamiento = d.EstadoTratamiento,
                Caras = NombresCaras.Select(nombre => new CaraItem
                {
                    Nombre = nombre,
                    Estado = d.Caras?.FirstOrDefault(c => c.Cara == nombre)?.Estado ?? "Sano"
                }).ToList()
            };
            // Superior: 11-28. Inferior: 31-48.
            if (d.NumeroDiente < 30)
                superiores.Add(item);
            else
                inferiores.Add(item);
        }

        // 2026-12-04 (rendimiento, 2): se carga primero el arco
        // superior completo y luego el inferior, con una pausa
        // entre arcos. Antes se llenaban los dos a la vez y en
        // cada tanda se medían 32 celdas juntas (16 por arco);
        // por separado el peor cuadro es de 16 celdas y la
        // pantalla responde antes. El ANR seguía saliendo con
        // las tandas mezcladas.
        async Task AgregarPorTandas(System.Collections.ObjectModel.ObservableCollection<DienteItem> destino, List<DienteItem> origen)
        {
            for (var i = 0; i < origen.Count; i += 8)
            {
                foreach (var item in origen.Skip(i).Take(8))
                    destino.Add(item);
                await Task.Delay(16);
            }
        }

        DientesSuperiores.Clear();
        DientesInferiores.Clear();
        await AgregarPorTandas(DientesSuperiores, superiores);
        await Task.Delay(200);
        await AgregarPorTandas(DientesInferiores, inferiores);

        // 2026-12-03 (selección para cita): al abrir en modo
        // selección, los dientes ya elegidos aparecen marcados.
        if (EnModoSeleccion && SeleccionDientes.PacienteId == PacienteId)
        {
            foreach (var item in DientesSuperiores.Concat(DientesInferiores))
                item.EnSeleccion = SeleccionDientes.Dientes.Contains(item.NumeroDiente);
            OnPropertyChanged(nameof(TextoSeleccion));
            OnPropertyChanged(nameof(HaySeleccion));
        }
    }

    private void SeleccionarDiente(DienteItem diente)
    {
        // En modo selección, tocar un diente lo marca o desmarca
        // para la cita; el editor de estado no se usa.
        if (EnModoSeleccion)
        {
            diente.EnSeleccion = !diente.EnSeleccion;
            OnPropertyChanged(nameof(TextoSeleccion));
            OnPropertyChanged(nameof(HaySeleccion));
            return;
        }

        MensajeError = string.Empty;
        MensajeExito = string.Empty;
        if (DienteSeleccionado is not null)
            DienteSeleccionado.Seleccionado = false;

        DienteSeleccionado = diente;
        diente.Seleccionado = true;
        CaraSeleccionada = "Oclusal";
        EstadoSeleccionado = diente.EstadoCara("Oclusal");
        Notas = diente.Notas ?? string.Empty;
        RefrescarEditorCaras();
        OnPropertyChanged(nameof(MuestraEditor));
    }

    private void SeleccionarCara(string nombre)
    {
        if (DienteSeleccionado is null || !NombresCaras.Contains(nombre))
            return;

        CaraSeleccionada = nombre;
        EstadoSeleccionado = DienteSeleccionado.EstadoCara(nombre);
        RefrescarEditorCaras();
    }

    private void RefrescarEditorCaras()
    {
        CarasEditor.Clear();
        if (DienteSeleccionado is null)
            return;

        foreach (var nombre in NombresCaras)
        {
            CarasEditor.Add(new CaraEditorItem
            {
                Nombre = nombre,
                Texto = $"{nombre} · {DienteSeleccionado.EstadoCara(nombre)}",
                EstaSeleccionada = nombre == CaraSeleccionada,
                AlElegir = n => SeleccionarCara(n)
            });
        }
    }

    private async Task ConfirmarSeleccionAsync()
    {
        var seleccionados = DientesSuperiores.Concat(DientesInferiores)
            .Where(d => d.EnSeleccion).Select(d => d.NumeroDiente).ToList();
        SeleccionDientes.Establecer(PacienteId, seleccionados);
        await Shell.Current.GoToAsync("..");
    }

    private void LimpiarSeleccion()
    {
        foreach (var item in DientesSuperiores.Concat(DientesInferiores))
            item.EnSeleccion = false;
        OnPropertyChanged(nameof(TextoSeleccion));
        OnPropertyChanged(nameof(HaySeleccion));
    }

    // Guarda la cara seleccionada (PUT /odontograma/cara). Las
    // notas son del diente y se guardan en la misma llamada.
    private async Task GuardarCaraAsync()
    {
        if (DienteSeleccionado is null)
        {
            MensajeError = "Toca un diente primero.";
            return;
        }

        using var _ = CargandoScope.Activar(v => EstaCargando = v);
        MensajeError = string.Empty;
        MensajeExito = string.Empty;

        var notas = string.IsNullOrWhiteSpace(Notas) ? null : Notas.Trim();
        var (ok, diente, error) = await _api.ActualizarCaraAsync(new ActualizarCaraRequest(
            PacienteId, DienteSeleccionado.NumeroDiente, CaraSeleccionada, EstadoSeleccionado, notas));
        if (!ok)
        {
            MensajeError = error ?? "El servidor no guardó la cara.";
            return;
        }

        // 2026-12-03 (color de la cara): se actualiza la cara en
        // pantalla con lo que se acaba de guardar, siempre, y si
        // el servidor devolvió el diente manda su Estado resumen.
        // Antes solo se actualizaba si venía el diente en la
        // respuesta; si venía vacío, el círculo no cambiaba de
        // color aunque el servidor sí lo había guardado.
        var cara = DienteSeleccionado.Caras.FirstOrDefault(c => c.Nombre == CaraSeleccionada);
        if (cara is not null)
            cara.Estado = EstadoSeleccionado;
        DienteSeleccionado.Notas = notas;
        DienteSeleccionado.RecalcularEstado();
        if (diente is not null)
        {
            DienteSeleccionado.Estado = diente.Estado;
            DienteSeleccionado.Notas = diente.Notas;
            DienteSeleccionado.EstadoTratamiento = diente.EstadoTratamiento;
            DienteSeleccionado.ActualizarCaras(diente.Caras ?? []);
        }
        else
        {
            DienteSeleccionado.RefrescarCaras();
        }
        RefrescarEditorCaras();
        MensajeExito = $"Diente {DienteSeleccionado.NumeroDiente}, cara {CaraSeleccionada} guardada como {EstadoSeleccionado}.";
    }

    // Pone las 5 caras en el estado elegido (PUT /odontograma).
    private async Task GuardarTodoElDienteAsync()
    {
        if (DienteSeleccionado is null)
        {
            MensajeError = "Toca un diente primero.";
            return;
        }

        using var _ = CargandoScope.Activar(v => EstaCargando = v);
        MensajeError = string.Empty;
        MensajeExito = string.Empty;

        var notas = string.IsNullOrWhiteSpace(Notas) ? null : Notas.Trim();
        var (ok, error) = await _api.ActualizarDienteAsync(new ActualizarDienteRequest(
            PacienteId, DienteSeleccionado.NumeroDiente, EstadoSeleccionado, notas));
        if (!ok)
        {
            MensajeError = error ?? "El servidor no guardó el diente.";
            return;
        }

        DienteSeleccionado.Estado = EstadoSeleccionado;
        DienteSeleccionado.Notas = notas;
        foreach (var cara in DienteSeleccionado.Caras)
            cara.Estado = EstadoSeleccionado;
        DienteSeleccionado.RefrescarCaras();
        RefrescarEditorCaras();
        MensajeExito = $"Diente {DienteSeleccionado.NumeroDiente} guardado como {EstadoSeleccionado} en sus 5 caras.";
    }

    private void OnPropertyChanged([CallerMemberName] string? nombre = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
}
