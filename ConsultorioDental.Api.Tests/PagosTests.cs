// PagosTests.cs — Pruebas de integración de /pagos (2026-12-02).

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

[TestFixture]
public class PagosTests : ApiTestBase
{
    [Test]
    public async Task Registrar_PagoValido_Devuelve201()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: 1, Monto: 800m, MetodoPago: "Efectivo", Estado: "Pagado"));

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var pago = await respuesta.Content.ReadFromJsonAsync<PagoDto>();
        Assert.That(pago!.Monto, Is.EqualTo(800m));
        Assert.That(pago.MetodoPago, Is.EqualTo("Efectivo"));
    }

    [Test]
    public async Task Registrar_PagoConMontoCero_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: 1, Monto: 0m, MetodoPago: "Efectivo", Estado: "Pagado"));

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Registrar_PagoDeCitaInexistente_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: 999, Monto: 800m, MetodoPago: "Efectivo", Estado: "Pagado"));

        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Comprobante_DevuelveFolio()
    {
        await AutenticarComoAdminAsync();

        var creado = await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: 1, Monto: 800m, MetodoPago: "Tarjeta", Estado: "Pagado"));
        var pago = await creado.Content.ReadFromJsonAsync<PagoDto>();

        var respuesta = await Cliente.GetAsync($"pagos/{pago!.PagoId}/comprobante");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var comprobante = await respuesta.Content.ReadFromJsonAsync<ComprobanteDto>();
        Assert.That(comprobante!.Folio, Is.EqualTo("PAG-0001"));
        Assert.That(comprobante.PacienteNombre, Is.EqualTo("María López"));
    }
}
