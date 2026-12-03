// AuthTests.cs — Pruebas de integración de /auth y de los permisos (2026-12-02).
// El login usa el admin sembrado por DbSeeder (admin / Admin123!).

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

[TestFixture]
public class AuthTests : ApiTestBase
{
    [Test]
    public async Task Login_CredencialesValidas_DevuelveToken()
    {
        var respuesta = await Cliente.PostAsJsonAsync("auth/login", new LoginDto("admin", "Admin123!"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var login = await respuesta.Content.ReadFromJsonAsync<LoginRespuestaDto>();
        Assert.That(login!.Token, Is.Not.Empty);
        Assert.That(login.Rol, Is.EqualTo("Admin"));
    }

    [Test]
    public async Task Login_CredencialesInvalidas_Devuelve401()
    {
        var respuesta = await Cliente.PostAsJsonAsync("auth/login", new LoginDto("admin", "incorrecta"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task SinToken_LlamarPacientes_Devuelve401()
    {
        var respuesta = await Cliente.GetAsync("pacientes");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Recepcionista_NoPuedeEliminar_Devuelve403()
    {
        await AutenticarComoAdminAsync();

        var creado = await Cliente.PostAsJsonAsync("auth/usuarios",
            new CrearUsuarioDto("recepcion", "Recep123!", "Recepcionista"));
        Assert.That(creado.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        await AutenticarComoAsync("recepcion", "Recep123!");
        var borrado = await Cliente.DeleteAsync("pacientes/1");
        Assert.That(borrado.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Bitacora_Recepcionista_Devuelve403_Admin_Devuelve200()
    {
        await AutenticarComoAdminAsync();

        var creado = await Cliente.PostAsJsonAsync("auth/usuarios",
            new CrearUsuarioDto("recepcion", "Recep123!", "Recepcionista"));
        Assert.That(creado.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        await AutenticarComoAsync("recepcion", "Recep123!");
        var comoRecepcionista = await Cliente.GetAsync("bitacora");
        Assert.That(comoRecepcionista.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        await AutenticarComoAdminAsync();
        var comoAdmin = await Cliente.GetAsync("bitacora");
        Assert.That(comoAdmin.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
