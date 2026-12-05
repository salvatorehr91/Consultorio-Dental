using Maui_ClinicaDental.Pages;
using Maui_ClinicaDental.Service;

namespace Maui_ClinicaDental
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // 2026-12-03 (roles): el menú se ajusta al rol al
            // abrirse y cada vez que aparece el Shell.
            Appearing += (_, _) => RefrescarMenu();
            RefrescarMenu();

            // 2026-12-04 (sesión expirada): si el API devuelve 401
            // (token vencido) se avisa y se vuelve al login. La
            // suscripción es única y estática: el evento vive en
            // ApiService y cada AppShell nuevo no debe suscribirse
            // otra vez (se acumularían avisos y navegaciones).
            if (!_sesionExpiradaSuscrita)
            {
                _sesionExpiradaSuscrita = true;
                ApiService.SesionExpirada += OnSesionExpirada;
            }

            Routing.RegisterRoute(nameof(NuevaCitaPage), typeof(NuevaCitaPage));
            Routing.RegisterRoute(nameof(NuevoPacientePage), typeof(NuevoPacientePage));
            Routing.RegisterRoute(nameof(PacientesPage), typeof(PacientesPage));
            Routing.RegisterRoute(nameof(CitasPage), typeof(CitasPage));
            Routing.RegisterRoute(nameof(PagosPage), typeof(PagosPage));
            // 2026-11-19 (editar/eliminar): páginas nuevas para
            // administrar dentistas y tratamientos.
            Routing.RegisterRoute(nameof(DentistasPage), typeof(DentistasPage));
            Routing.RegisterRoute(nameof(TratamientosPage), typeof(TratamientosPage));
            // 2026-11-19: formularios de dentista y tratamiento (crear
            // y editar, con todos los campos a la vez en pantalla).
            Routing.RegisterRoute(nameof(NuevoDentistaPage), typeof(NuevoDentistaPage));
            Routing.RegisterRoute(nameof(NuevoTratamientoPage), typeof(NuevoTratamientoPage));
            // 2026-11-19: reportes del consultorio.
            Routing.RegisterRoute(nameof(ReportesPage), typeof(ReportesPage));
            // 2026-11-20: login de administrador.
            Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
            // 2026-11-20: administración de usuarios (solo Admin).
            Routing.RegisterRoute(nameof(UsuariosPage), typeof(UsuariosPage));
            Routing.RegisterRoute(nameof(NuevoUsuarioPage), typeof(NuevoUsuarioPage));
            // 2026-11-21: bitácora de cambios (solo Admin).
            Routing.RegisterRoute(nameof(BitacoraPage), typeof(BitacoraPage));
            // 2026-12-03 (odontograma y ficha): sin estas dos rutas
            // Shell no encuentra OdontogramaPage ni FichaClinicaPage
            // y la app se cierra con "unable to figure out route".
            Routing.RegisterRoute(nameof(OdontogramaPage), typeof(OdontogramaPage));
            Routing.RegisterRoute(nameof(FichaClinicaPage), typeof(FichaClinicaPage));
        }

        private static bool _sesionExpiradaSuscrita;

        // 2026-12-04 (sesión expirada): el token venció. Se avisa
        // "Tu sesión expiró" y se vuelve al login, igual que al
        // cerrar sesión a mano (Application.Current.MainPage = new
        // LoginPage()). Es estático para no retener un AppShell
        // viejo: el evento es estático y el Shell se recrea en cada
        // inicio de sesión. El evento llega desde el hilo de la
        // llamada HTTP, así que se pasa por el Dispatcher de la UI.
        private static void OnSesionExpirada()
        {
            Application.Current?.Dispatcher.Dispatch(async () =>
            {
                var pagina = Application.Current?.MainPage;
                if (pagina is LoginPage)
                    return;
                if (pagina is not null)
                    await pagina.DisplayAlert(
                        "Sesión expirada",
                        "Tu sesión expiró. Vuelve a iniciar sesión.",
                        "OK");
                Application.Current!.MainPage = new LoginPage();
            });
        }

        // 2026-12-03 (roles): muestra solo las pantallas del rol
        // que inició sesión. El Dentista no ve Dentistas,
        // Tratamientos ni Reportes; Bitácora y Administrar usuarios
        // son solo de Admin. Esto solo oculta: el servidor sigue
        // bloqueando con 403 lo que no corresponde a cada rol, y los
        // handlers de Bitácora y Usuarios conservan su aviso.
        // Corrección: MenuItem NO tiene IsVisible (no es un
        // VisualElement) y Shell NO tiene una colección MenuItems
        // accesible (verificado en Microsoft Learn: MenuItems es
        // propiedad de BaseShellItem, no de Shell), así que no se
        // puede quitar el ítem del menú desde aquí. Lo que sí se
        // puede es deshabilitarlo: el ítem se ve gris y no se puede
        // tocar. Los botones de MainPage sí desaparecen (son
        // controles visuales y usan IsVisible).
        private async void RefrescarMenu()
        {
            await ApiService.CargarSesionGuardadaAsync();
            var api = new ApiService();
            MenuDentistas.IsEnabled = !api.EsDentista;
            MenuTratamientos.IsEnabled = !api.EsDentista;
            MenuReportes.IsEnabled = !api.EsDentista;
            MenuBitacora.IsEnabled = api.EsAdmin;
            MenuUsuarios.IsEnabled = api.EsAdmin;
        }

        // 2026-11-20 (menú): acceso directo a una pantalla. La
        // misma acción que los botones de MainPage: navegación
        // relativa con el nombre de la ruta, tal como lo hace
        // NavegarAsync en MainPageViewModel (GoToAsync("CitasPage"),
        // sin "//"). El nombre de la pantalla viene en
        // CommandParameter del menú.
        // 2026-11-20 (corrección): el menú lateral se cierra ANTES
        // de navegar. Navegar con el menú abierto cerraba la app
        // en Android. Si la ruta falla, se muestra el error en vez
        // de cerrar la app, igual que los botones de MainPage.
        // "Inicio" vuelve a MainPage con PopToRootAsync: saca de la
        // pila todas las pantallas hasta llegar a la principal.
        private async void IrPagina_Clicked(object? sender, EventArgs e)
        {
            Shell.Current.FlyoutIsPresented = false;
            if (sender is not MenuItem item || item.CommandParameter is not string pagina)
                return;

            try
            {
                if (pagina == "MainPage")
                    await Shell.Current.Navigation.PopToRootAsync();
                else
                    await Shell.Current.GoToAsync(pagina);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlertAsync(
                    $"No se pudo abrir {item.Text}",
                    $"Ruta '{pagina}': {ex.Message}\nRevisa que esté registrada en AppShell.xaml.cs con Routing.RegisterRoute.",
                    "OK");
            }
        }

        // 2026-11-21 (reportes): abre la bitácora solo si el
        // logueado es Admin o Recepcionista; si no, avisa y no abre (el servidor
        // también lo bloquea con 403).
        private async void VerReportes_Clicked(object? sender, EventArgs e)
        {
            Shell.Current.FlyoutIsPresented = false;
            await ApiService.CargarSesionGuardadaAsync();
            if (new ApiService().EsDentista)
            {
                await DisplayAlertAsync(
                    "Solo Admin o Recepcionista",
                    "Los reportes son solo para el administrador o recepcionista.",
                    "OK");
                return;
            }
            await Shell.Current.GoToAsync(nameof(BitacoraPage));
        }

        // 2026-11-21 (bitácora): abre la bitácora solo si el
        // logueado es Admin; si no, avisa y no abre (el servidor
        // también lo bloquea con 403).
        private async void VerBitacora_Clicked(object? sender, EventArgs e)
        {
            Shell.Current.FlyoutIsPresented = false;
            await ApiService.CargarSesionGuardadaAsync();
            if (!new ApiService().EsAdmin)
            {
                await DisplayAlertAsync(
                    "Solo Admin",
                    "La bitácora es solo para el administrador.",
                    "OK");
                return;
            }
            await Shell.Current.GoToAsync(nameof(BitacoraPage));
        }

        // 2026-11-25 (actualización): revisión manual. Cierra el
        // menú primero, como los demás handlers.
        private async void BuscarActualizacion_Clicked(object? sender, EventArgs e)
        {
            Shell.Current.FlyoutIsPresented = false;
            await ActualizacionService.RevisarAsync(manual: true);
        }

        // 2026-11-20 (usuarios): abre la administración de
        // usuarios solo si el logueado es Admin; si no, avisa y no
        // abre (el servidor también lo bloquea con 403).
        private async void AdministrarUsuarios_Clicked(object? sender, EventArgs e)
        {
            Shell.Current.FlyoutIsPresented = false;
            await ApiService.CargarSesionGuardadaAsync();
            if (!new ApiService().EsAdmin)
            {
                await DisplayAlertAsync(
                    "Solo Admin",
                    "Administrar usuarios es solo para el administrador.",
                    "OK");
                return;
            }
            await Shell.Current.GoToAsync(nameof(UsuariosPage));
        }

        // 2026-11-20 (login): confirma, borra el token y vuelve a
        // la página de login.
        private async void CerrarSesion_Clicked(object? sender, EventArgs e)
        {
            Shell.Current.FlyoutIsPresented = false;
            var confirmar = await DisplayAlertAsync(
                "Cerrar sesión", "¿Cerrar la sesión?", "Sí", "Cancelar");
            if (!confirmar) return;

            await ApiService.CerrarSesionAsync();
            Application.Current!.MainPage = new LoginPage();
        }
    }
}