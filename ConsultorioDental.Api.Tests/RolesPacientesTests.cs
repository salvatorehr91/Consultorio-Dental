// RolesPacientesTests.cs — Pantallas por rol (2026-12-03).
// El Dentista ve solo a sus pacientes (los que tienen al menos
// una cita con él): la lista, el conteo, el detalle, la ficha y
// el odontograma. Los reportes son 403 para el Dentista y 200
// para Admin y Recepcionista.

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

public class RolesPacientesTests : ApiTestBase
{
    private async Task AutenticarComoDentista1Async()
    {
        await AutenticarComoAdminAsync();
        var creado = await Cliente.PostAsJsonAsync("auth/usuarios",
            new CrearUsuarioDto("ana", "Dentista123!", "Dentista", 1));
        Assert.That(creado.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        await AutenticarComoAsync("ana", "Dentista123!");
    }

    private async Task AutenticarComoRecepcionistaAsync()
    {
        await AutenticarComoAdminAsync();
        var creado = await Cliente.PostAsJsonAsync("auth/usuarios",
            new CrearUsuarioDto("recep", "Recep1234!", "Recepcionista", null));
        Assert.That(creado.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        await AutenticarComoAsync("recep", "Recep1234!");
    }

    // 2026-12-03 (paciente sin citas): lo da de alta el Admin
    // (como haría la recepcionista) y devuelve su id. No tiene
    // citas con nadie todavía.
    private async Task<int> CrearPacienteSinCitasAsync()
    {
        await AutenticarComoAdminAsync();
        var respuesta = await Cliente.PostAsJsonAsync("pacientes", new CrearPacienteDto(
            Nombre: "Pedro",
            Apellido: "Sánchez",
            FechaNacimiento: new DateTime(1992, 3, 15),
            Telefono: "555-1004",
            Email: null,
            Direccion: null));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var creado = await respuesta.Content.ReadFromJsonAsync<PacienteDto>();
        return creado!.PacienteId;
    }

    [Test]
    public async Task Pacientes_Dentista_SoloSusPacientes()
    {
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync("pacientes");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var pacientes = await respuesta.Content.ReadFromJsonAsync<List<PacienteDto>>();
        // La dentista 1 (Ana Pérez) tiene citas con María López
        // (1) y Sofía Mendoza (3); Carlos Ruiz (2) es del
        // dentista 2.
        Assert.That(pacientes!.Select(p => p.PacienteId), Is.EquivalentTo(new[] { 1, 3 }));
    }

    [Test]
    public async Task Pacientes_Dentista_BuscarSoloEntreLosSuyos()
    {
        await AutenticarComoDentista1Async();

        var pacientes = await Cliente.GetFromJsonAsync<List<PacienteDto>>("pacientes?buscar=Carlos");
        Assert.That(pacientes, Is.Empty);
    }

    [Test]
    public async Task Pacientes_Admin_VeATodos()
    {
        await AutenticarComoAdminAsync();

        var pacientes = await Cliente.GetFromJsonAsync<List<PacienteDto>>("pacientes");
        Assert.That(pacientes, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task Pacientes_Dentista_CountSoloSusPacientes()
    {
        await AutenticarComoDentista1Async();

        var count = await Cliente.GetFromJsonAsync<int>("pacientes/count");
        Assert.That(count, Is.EqualTo(2));
    }

    [Test]
    public async Task Pacientes_Dentista_DetalleDePacienteAjeno_Devuelve404()
    {
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync("pacientes/2");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Pacientes_Dentista_DetalleDePacientePropio_Devuelve200()
    {
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync("pacientes/1");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Pacientes_Dentista_FichaDePacienteAjeno_Devuelve404()
    {
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync("pacientes/2/ficha-clinica");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Pacientes_Dentista_OdontogramaDePacienteAjeno_Devuelve404()
    {
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync("odontograma/paciente/2");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Pacientes_Dentista_ActualizarCaraDePacienteAjeno_Devuelve404()
    {
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(2, 16, "Oclusal", "Caries"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // 2026-12-03 (paciente sin citas): el Dentista sí ve a un
    // paciente recién dado de alta (por él o por otro usuario),
    // en la lista, el buscador, el conteo, el detalle, la ficha
    // y el odontograma. Sin esto no podía crearle su primera cita.
    [Test]
    public async Task Pacientes_Dentista_VePacienteSinCitas()
    {
        var idNuevo = await CrearPacienteSinCitasAsync();
        await AutenticarComoDentista1Async();

        var pacientes = await Cliente.GetFromJsonAsync<List<PacienteDto>>("pacientes");
        Assert.That(pacientes!.Select(p => p.PacienteId), Is.EquivalentTo(new[] { 1, 3, idNuevo }));
    }

    [Test]
    public async Task Pacientes_Dentista_BuscarPacienteSinCitas()
    {
        var idNuevo = await CrearPacienteSinCitasAsync();
        await AutenticarComoDentista1Async();

        var pacientes = await Cliente.GetFromJsonAsync<List<PacienteDto>>("pacientes?buscar=Pedro");
        Assert.That(pacientes!.Select(p => p.PacienteId), Is.EquivalentTo(new[] { idNuevo }));
    }

    [Test]
    public async Task Pacientes_Dentista_CountIncluyePacienteSinCitas()
    {
        await CrearPacienteSinCitasAsync();
        await AutenticarComoDentista1Async();

        var count = await Cliente.GetFromJsonAsync<int>("pacientes/count");
        Assert.That(count, Is.EqualTo(3));
    }

    [Test]
    public async Task Pacientes_Dentista_DetalleDePacienteSinCitas_Devuelve200()
    {
        var idNuevo = await CrearPacienteSinCitasAsync();
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync($"pacientes/{idNuevo}");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Pacientes_Dentista_FichaDePacienteSinCitas_Devuelve200()
    {
        var idNuevo = await CrearPacienteSinCitasAsync();
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync($"pacientes/{idNuevo}/ficha-clinica");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Pacientes_Dentista_OdontogramaDePacienteSinCitas_Devuelve200()
    {
        var idNuevo = await CrearPacienteSinCitasAsync();
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync($"odontograma/paciente/{idNuevo}");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Reportes_Dentista_Devuelve403()
    {
        await AutenticarComoDentista1Async();

        var respuesta = await Cliente.GetAsync("reportes/resumen");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Reportes_Recepcionista_Devuelve200()
    {
        await AutenticarComoRecepcionistaAsync();

        var respuesta = await Cliente.GetAsync("reportes/resumen");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
