// ApiTestBase.cs — Base para las pruebas de integración del API (2026-12-03).
// Levanta el API real en memoria (WebApplicationFactory) con SQL Server,
// no con InMemory. El API, los controladores, las rutas y el JWT son
// los reales; solo cambia la base: las pruebas corren contra
// ConsultorioDental_Tests, una base aparte en el mismo SQL Server de
// desarrollo. NUNCA contra la base de desarrollo ni contra staging o
// producción (hay un candado abajo que lo impide: si la cadena no
// apunta a la base de pruebas, el SetUp falla antes de correr nada).
//
// Por qué una base aparte y no la de desarrollo: cada prueba borra
// todas las filas y vuelve a sembrar. Si fuera la base de desarrollo,
// cada corrida borraría los datos que creaste a mano probando la app.
//
// Requisitos en tu PC: SQL Server corriendo y la base
// ConsultorioDental_Tests creada una sola vez (ver Tests-NOTAS.md).
// La cadena sale de la misma configuración del API (variable de
// entorno ConnectionStrings__DefaultConnection de desarrollo).

using ConsultorioDental.Api.Context;
using ConsultorioDental.Api.Data;
using ConsultorioDental.Api.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using NUnit.Framework;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

public class ApiTestBase
{
    // La base de pruebas. Cambia este nombre solo si quieres que las
    // pruebas apunten a otra base; nunca pongas aquí la de desarrollo.
    private const string BasePruebas = "ConsultorioDental_Tests";

    private WebApplicationFactory<Program> _fabrica = null!;
    protected HttpClient Cliente = null!;

    [OneTimeSetUp]
    public void CrearFabrica()
    {
        _fabrica = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices((contexto, servicios) =>
                {
                    // Quita el DbContext que trae el API (opciones +
                    // configuración con UseSqlServer). Hay que quitar
                    // los DOS registros: si solo se quitan las opciones,
                    // la configuración vieja queda y EF Core aplica
                    // dos proveedores a la vez ("Only a single database
                    // provider can be registered").
                    var aQuitar = servicios
                        .Where(d => d.ServiceType == typeof(DbContextOptions<ConsultorioDbContext>)
                                 || d.ServiceType == typeof(IDbContextOptionsConfiguration<ConsultorioDbContext>))
                        .ToList();
                    foreach (var descriptor in aQuitar)
                        servicios.Remove(descriptor);

                    // Cadena de desarrollo, con solo el nombre de la
                    // base cambiado a la de pruebas.
                    var cadenaDesarrollo = contexto.Configuration.GetConnectionString("DefaultConnection")
                        ?? contexto.Configuration.GetConnectionString("SqlConnection")
                        ?? throw new InvalidOperationException(
                            "Falta la cadena de conexión de desarrollo ('DefaultConnection'). " +
                            "Ponla como variable de entorno 'ConnectionStrings__DefaultConnection'.");
                    var constructor = new SqlConnectionStringBuilder(cadenaDesarrollo)
                    {
                        InitialCatalog = BasePruebas
                    };
                    var cadenaPruebas = constructor.ConnectionString;

                    // Candado: las pruebas solo corren contra la base
                    // de pruebas, jamás contra desarrollo, staging o
                    // producción.
                    if (!string.Equals(constructor.InitialCatalog, BasePruebas, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException(
                            $"Las pruebas solo pueden correr contra '{BasePruebas}'.");

                    servicios.AddDbContext<ConsultorioDbContext>(opciones =>
                        opciones.UseSqlServer(cadenaPruebas));
                });
            });
    }

    [SetUp]
    public async Task PrepararBaseAsync()
    {
        // BaseAddress en https para no pasar por la redirección
        // a HTTPS del API (el servidor de pruebas la atiende en
        // memoria, pero así se evita el salto extra).
        Cliente = _fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        using var alcance = _fabrica.Services.CreateScope();
        var db = alcance.ServiceProvider.GetRequiredService<ConsultorioDbContext>();

        // Crea la base y las tablas si no existen (la base se crea
        // una sola vez en SSMS; ver Tests-NOTAS.md).
        await db.Database.EnsureCreatedAsync();

        // Limpia las tablas sin borrar la base (así el login solo
        // necesita permisos sobre la base de pruebas, no crear ni
        // borrar bases). Orden: primero las que dependen de otras.
        await db.Bitacora.ExecuteDeleteAsync();
        await db.Pagos.ExecuteDeleteAsync();
        await db.CitaTratamientos.ExecuteDeleteAsync();
        await db.CitaDientes.ExecuteDeleteAsync();
        // 2026-12-03 (caras): las caras dependen del diente
        // (OdontogramaCara.OdontogramaId), así que se borran
        // antes que Odontograma.
        await db.OdontogramaCaras.ExecuteDeleteAsync();
        await db.Odontograma.ExecuteDeleteAsync();
        await db.Citas.ExecuteDeleteAsync();
        await db.Pacientes.ExecuteDeleteAsync();
        // CORRECCIÓN 2026-12-03: Usuarios va ANTES que Dentistas.
        // El usuario Dentista apunta a Dentistas (Usuarios.DentistaId,
        // FK con Restrict), así que borrar Dentistas con un usuario
        // dentista todavía en la tabla da el error 547
        // (FK_Usuarios_Dentistas). Bitacora ya se borró arriba, así
        // que Usuarios no tiene nada que lo bloquee aquí.
        await db.Usuarios.ExecuteDeleteAsync();
        await db.Dentistas.ExecuteDeleteAsync();
        await db.Tratamientos.ExecuteDeleteAsync();

        // Reinicia los identity para que cada prueba empiece en 1
        // (las pruebas asumen citas 1, 2 y 3 y pacientes 1-3).
        // CitaDientes no va aquí: su clave es compuesta (CitaId,
        // NumeroDiente) y no tiene identity; CHECKIDENT fallaría.
        // OdontogramaCara tampoco (clave compuesta OdontogramaId,
        // Cara, sin identity).
        foreach (var tabla in new[] { "Bitacora", "Pagos", "CitaTratamientos", "Odontograma", "Citas", "Pacientes", "Usuarios", "Dentistas", "Tratamientos" })
        {
            // En una base recien creada (CI) la tabla nunca tuvo filas y
            // SQL Server usa el valor de RESEED tal cual: con 0 el primer
            // Id seria 0 y la siembra (DentistaId 1 y 2) rompe la FK.
            // Si last_value es NULL nunca se inserto: reseed a 1.
            // Si ya hubo filas, reseed a 0 y el siguiente Id es 1.
            await db.Database.ExecuteSqlRawAsync($"""
                DECLARE @ultimo sql_variant = (
                    SELECT last_value FROM sys.identity_columns
                    WHERE object_id = OBJECT_ID('dbo.{tabla}'));
                IF @ultimo IS NULL
                    DBCC CHECKIDENT ('{tabla}', RESEED, 1);
                ELSE
                    DBCC CHECKIDENT ('{tabla}', RESEED, 0);
                """);
        }

        // El seeder crea el admin inicial (admin / Admin123!).
        await DbSeeder.CrearAdminInicialAsync(alcance.ServiceProvider);
        await SembrarDatosAsync(db);
    }

    [TearDown]
    public void Limpiar() => Cliente?.Dispose();

    // Los mismos datos de ejemplo del script SQL, para que las
    // pruebas lean igual que la app.
    private static async Task SembrarDatosAsync(ConsultorioDbContext db)
    {
        db.Dentistas.AddRange(
            new Dentista { Nombre = "Ana", Apellido = "Pérez", Especialidad = "General", Telefono = "555-0101" },
            new Dentista { Nombre = "Luis", Apellido = "Gómez", Especialidad = "Ortodoncia", Telefono = "555-0102" });

        db.Pacientes.AddRange(
            new Paciente { Nombre = "María", Apellido = "López", FechaNacimiento = new DateTime(1990, 5, 12), Telefono = "555-1001" },
            new Paciente { Nombre = "Carlos", Apellido = "Ruiz", FechaNacimiento = new DateTime(1985, 9, 3), Telefono = "555-1002" },
            new Paciente { Nombre = "Sofía", Apellido = "Mendoza", FechaNacimiento = new DateTime(1998, 2, 20), Telefono = "555-1003" });

        db.Tratamientos.AddRange(
            new Tratamiento { Nombre = "Limpieza dental", Precio = 800m, DuracionMinutos = 45 },
            new Tratamiento { Nombre = "Revisión general", Precio = 500m, DuracionMinutos = 30 },
            new Tratamiento { Nombre = "Ortodoncia — revisión", Precio = 1200m, DuracionMinutos = 60 });

        await db.SaveChangesAsync();

        // Las 3 citas de hoy (ids 1, 2 y 3, en ese orden).
        // "Hoy" en hora de Mexico, igual que HoyEnMexico() del API.
        // DateTime.Today usa la zona de la maquina: en CI (UTC) de noche
        // ya es el dia siguiente y las citas sembradas no cuentan como
        // de hoy.
        var zonaMexico = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Central Standard Time" : "America/Mexico_City");
        var hoy = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zonaMexico).Date;
        db.Citas.AddRange(
            new Cita { PacienteId = 1, DentistaId = 1, FechaHora = hoy.AddHours(9), DuracionMinutos = 45, Estado = "Confirmada", Motivo = "Limpieza dental" },
            new Cita { PacienteId = 2, DentistaId = 2, FechaHora = hoy.AddHours(10), DuracionMinutos = 60, Estado = "Programada", Motivo = "Ortodoncia — revisión" },
            new Cita { PacienteId = 3, DentistaId = 1, FechaHora = hoy.AddHours(11).AddMinutes(30), DuracionMinutos = 30, Estado = "Confirmada", Motivo = "Revisión general" });

        await db.SaveChangesAsync();
    }

    protected async Task<string> ObtenerTokenAsync(string usuario, string password)
    {
        var respuesta = await Cliente.PostAsJsonAsync("auth/login", new LoginDto(usuario, password));
        respuesta.EnsureSuccessStatusCode();
        var login = await respuesta.Content.ReadFromJsonAsync<LoginRespuestaDto>();
        return login!.Token;
    }

    protected async Task AutenticarComoAdminAsync()
    {
        var token = await ObtenerTokenAsync("admin", "Admin123!");
        Cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected async Task AutenticarComoAsync(string usuario, string password)
    {
        var token = await ObtenerTokenAsync(usuario, password);
        Cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
