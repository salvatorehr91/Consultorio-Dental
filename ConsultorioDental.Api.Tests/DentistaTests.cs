// DentistaTests.cs — Rol Dentista (2026-12-03).
// El usuario Dentista ve solo sus citas: la semilla tiene 3 citas
// de hoy (1 y 3 del dentista 1, Ana Pérez; 2 del dentista 2, Luis
// Gómez). La dentista "ana" está ligada al dentista 1.

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

public class DentistaTests : ApiTestBase
{
    private async Task CrearUsuarioDentistaAsync()
    {
        await AutenticarComoAdminAsync();
        var creado = await Cliente.PostAsJsonAsync("auth/usuarios",
            new CrearUsuarioDto("ana", "Dentista123!", "Dentista", 1));
        Assert.That(creado.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task Dentista_Hoy_SoloSusCitas()
    {
        await CrearUsuarioDentistaAsync();
        await AutenticarComoAsync("ana", "Dentista123!");

        var respuesta = await Cliente.GetAsync("citas/hoy");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var citas = await respuesta.Content.ReadFromJsonAsync<List<CitaDto>>();
        Assert.That(citas, Has.Count.EqualTo(2));
        Assert.That(citas!.All(c => c.DentistaId == 1), Is.True);
    }

    [Test]
    public async Task Dentista_Lista_SoloSusCitas()
    {
        await CrearUsuarioDentistaAsync();
        await AutenticarComoAsync("ana", "Dentista123!");

        var respuesta = await Cliente.GetAsync("citas");
        var citas = await respuesta.Content.ReadFromJsonAsync<List<CitaDto>>();
        Assert.That(citas, Has.Count.EqualTo(2));
        Assert.That(citas!.All(c => c.DentistaId == 1), Is.True);
    }

    [Test]
    public async Task Dentista_DetalleDeCitaAjena_Devuelve404()
    {
        await CrearUsuarioDentistaAsync();
        await AutenticarComoAsync("ana", "Dentista123!");

        // La cita 2 es del dentista 2.
        var respuesta = await Cliente.GetAsync("citas/2");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Dentista_CrearCitaParaOtroDentista_Devuelve400()
    {
        await CrearUsuarioDentistaAsync();
        await AutenticarComoAsync("ana", "Dentista123!");

        var creada = await Cliente.PostAsJsonAsync("citas",
            new CrearCitaDto(1, 2, DateTime.Today.AddHours(14), 30, "Programada", "Revisión", null, null));
        Assert.That(creada.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Dentista_CrearCitaPropia_Devuelve201()
    {
        await CrearUsuarioDentistaAsync();
        await AutenticarComoAsync("ana", "Dentista123!");

        var creada = await Cliente.PostAsJsonAsync("citas",
            new CrearCitaDto(1, 1, DateTime.Today.AddHours(14), 30, "Programada", "Revisión", null, null));
        Assert.That(creada.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

    [Test]
    public async Task Dentista_CrearSinDentistaLigado_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var creado = await Cliente.PostAsJsonAsync("auth/usuarios",
            new CrearUsuarioDto("suelto", "Dentista123!", "Dentista"));
        Assert.That(creado.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Recepcionista_Hoy_VeTodasLasCitas()
    {
        await AutenticarComoAdminAsync();
        var creado = await Cliente.PostAsJsonAsync("auth/usuarios",
            new CrearUsuarioDto("recepcion", "Recep123!", "Recepcionista"));
        Assert.That(creado.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        await AutenticarComoAsync("recepcion", "Recep123!");
        var respuesta = await Cliente.GetAsync("citas/hoy");
        var citas = await respuesta.Content.ReadFromJsonAsync<List<CitaDto>>();
        Assert.That(citas, Has.Count.EqualTo(3));
    }
}
