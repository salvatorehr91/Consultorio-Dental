// CitasTests.cs — Pruebas de integración de /citas (2026-12-02).
// Cada prueba parte de la siembra de ApiTestBase: 3 citas de hoy
// (ids 1, 2 y 3), pacientes 1-3, dentistas 1-2, tratamientos 1-3.

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

[TestFixture]
public class CitasTests : ApiTestBase
{
    [Test]
    public async Task Hoy_DevuelveLasCitasDeHoy()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("citas/hoy");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var citas = await respuesta.Content.ReadFromJsonAsync<List<CitaDto>>();
        Assert.That(citas, Is.Not.Null);
        Assert.That(citas!.Count, Is.EqualTo(3));
        Assert.That(citas.Select(c => c.PacienteNombre), Does.Contain("María López"));
    }

    [Test]
    public async Task Crear_CitaValida_Devuelve201YSePuedeConsultar()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Programada",
            Motivo: "Limpieza dental",
            Notas: null,
            TratamientoId: 1));

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var creada = await respuesta.Content.ReadFromJsonAsync<CitaDto>();
        Assert.That(creada, Is.Not.Null);
        Assert.That(creada!.PacienteNombre, Is.EqualTo("María López"));

        var consulta = await Cliente.GetAsync($"citas/{creada.CitaId}");
        Assert.That(consulta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Crear_CitaConPacienteInexistente_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 999,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Programada",
            Motivo: null,
            Notas: null,
            TratamientoId: null));

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Crear_CitaConEstadoInvalido_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Inventado",
            Motivo: null,
            Notas: null,
            TratamientoId: null));

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task CambiarEstado_ACompletada_Devuelve200()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("citas/1/estado", new CambiarEstadoDto("Completada"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var cita = await respuesta.Content.ReadFromJsonAsync<CitaDto>();
        Assert.That(cita!.Estado, Is.EqualTo("Completada"));
    }

    [Test]
    public async Task CambiarEstado_Invalido_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("citas/1/estado", new CambiarEstadoDto("Inventado"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Eliminar_CitaConPagos_Devuelve409()
    {
        await AutenticarComoAdminAsync();

        var pago = await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: 1, Monto: 800m, MetodoPago: "Efectivo", Estado: "Pagado"));
        Assert.That(pago.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var borrado = await Cliente.DeleteAsync("citas/1");
        Assert.That(borrado.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task Nuevas_DevuelveConteoEIdMayor()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("citas/nuevas?desdeId=0");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var nuevas = await respuesta.Content.ReadFromJsonAsync<NuevasCitasDto>();
        Assert.That(nuevas!.Cantidad, Is.EqualTo(3));
        Assert.That(nuevas.UltimoId, Is.EqualTo(3));
    }
}
