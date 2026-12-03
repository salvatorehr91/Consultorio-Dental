// BitacoraServiceTests.cs — Prueba unitaria con Moq (2026-12-02).
// Aquí sí se usa Moq: BitacoraService depende de IHttpContextAccessor
// (de dónde saca el usuario logueado) y de la base de datos. La base
// es una InMemory real; el HttpContext es un falso de Moq con un
// usuario Admin. Así se prueba el servicio aislado, sin levantar
// el API ni hacer peticiones HTTP.

using ConsultorioDental.Api.Context;
using ConsultorioDental.Api.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using System.Security.Claims;

namespace ConsultorioDental.Api.Tests;

[TestFixture]
public class BitacoraServiceTests
{
    private static ConsultorioDbContext CrearBase()
    {
        var opciones = new DbContextOptionsBuilder<ConsultorioDbContext>()
            .UseInMemoryDatabase("BitacoraTests_" + Guid.NewGuid())
            .Options;
        return new ConsultorioDbContext(opciones);
    }

    private static Mock<IHttpContextAccessor> AccesorConUsuario(string id, string nombre)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, id),
            new(ClaimTypes.Name, nombre)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        var contexto = new DefaultHttpContext { User = principal };

        var mock = new Mock<IHttpContextAccessor>();
        mock.SetupGet(h => h.HttpContext).Returns(contexto);
        return mock;
    }

    [Test]
    public async Task RegistrarAsync_ConUsuarioLogueado_GuardaEnBitacora()
    {
        using var db = CrearBase();
        var servicio = new BitacoraService(db, AccesorConUsuario("1", "admin").Object);

        await servicio.RegistrarAsync("Crear", "Paciente", 5, "María López");

        Assert.That(db.Bitacora.Count(), Is.EqualTo(1));
        var registro = db.Bitacora.Single();
        Assert.That(registro.Accion, Is.EqualTo("Crear"));
        Assert.That(registro.Entidad, Is.EqualTo("Paciente"));
        Assert.That(registro.EntidadId, Is.EqualTo(5));
        Assert.That(registro.UsuarioId, Is.EqualTo(1));
        Assert.That(registro.UsuarioNombre, Is.EqualTo("admin"));
    }

    [Test]
    public async Task RegistrarAsync_SinUsuario_NoGuardaNada()
    {
        using var db = CrearBase();
        var mock = new Mock<IHttpContextAccessor>();
        mock.SetupGet(h => h.HttpContext).Returns((HttpContext?)null);
        var servicio = new BitacoraService(db, mock.Object);

        await servicio.RegistrarAsync("Crear", "Paciente", 5, "María López");

        Assert.That(db.Bitacora.Count(), Is.EqualTo(0));
    }
}
