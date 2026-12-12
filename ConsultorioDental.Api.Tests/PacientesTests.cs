// PacientesTests.cs — Pruebas de integración de /pacientes (2026-12-02).

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

[TestFixture]
public class PacientesTests : ApiTestBase
{
    [Test]
    public async Task Lista_DevuelveLosPacientes()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("pacientes");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var pacientes = await respuesta.Content.ReadFromJsonAsync<List<PacienteDto>>();
        Assert.That(pacientes, Is.Not.Null);
        Assert.That(pacientes!.Count, Is.EqualTo(3));
    }

    [Test]
    public async Task Buscar_PorNombre_FiltraLaLista()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("pacientes?buscar=María");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var pacientes = await respuesta.Content.ReadFromJsonAsync<List<PacienteDto>>();
        Assert.That(pacientes!.Count, Is.EqualTo(1));
        Assert.That(pacientes[0].Nombre, Is.EqualTo("María"));
    }

    [Test]
    public async Task Crear_PacienteValido_Devuelve201()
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
        Assert.That(creado!.Nombre, Is.EqualTo("Pedro"));
        Assert.That(creado.Apellido, Is.EqualTo("Sánchez"));
    }

    [Test]
    public async Task Crear_PacienteSinNombre_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PostAsJsonAsync("pacientes", new CrearPacienteDto(
            Nombre: string.Empty,
            Apellido: "Sánchez",
            FechaNacimiento: null,
            Telefono: null,
            Email: null,
            Direccion: null));

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Eliminar_Paciente_EsBajaLogica_YaNoSaleEnLaLista()
    {
        await AutenticarComoAdminAsync();

        var borrado = await Cliente.DeleteAsync("pacientes/1");
        Assert.That(borrado.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var respuesta = await Cliente.GetAsync("pacientes");
        var pacientes = await respuesta.Content.ReadFromJsonAsync<List<PacienteDto>>();
        Assert.That(pacientes!.Count, Is.EqualTo(2));
        Assert.That(pacientes.Select(p => p.PacienteId), Does.Not.Contain(1));
    }
}
