// ReportesVersionTests.cs — Pruebas de integración de /reportes y /version (2026-12-02).

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

[TestFixture]
public class ReportesVersionTests : ApiTestBase
{
    [Test]
    public async Task Resumen_SinPagos_Devuelve200ConTotalesEnCero()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("reportes/resumen");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var resumen = await respuesta.Content.ReadFromJsonAsync<ResumenReporteDto>();
        Assert.That(resumen!.TotalCobrado, Is.EqualTo(0m));
        Assert.That(resumen.TotalCitas, Is.EqualTo(3));
    }

    [Test]
    public async Task Resumen_ConPagoCuentaSoloLoPagado()
    {
        await AutenticarComoAdminAsync();

        var pago = await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: 1, Monto: 800m, MetodoPago: "Efectivo", Estado: "Pagado"));
        Assert.That(pago.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var respuesta = await Cliente.GetAsync("reportes/resumen");
        var resumen = await respuesta.Content.ReadFromJsonAsync<ResumenReporteDto>();
        Assert.That(resumen!.TotalCobrado, Is.EqualTo(800m));
        Assert.That(resumen.CantidadPagos, Is.EqualTo(1));
    }

    [Test]
    public async Task CobrosPorDia_Devuelve200()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("reportes/cobros-por-dia");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Version_SinToken_Devuelve200()
    {
        // GET /version es público a propósito (la app lo consulta
        // al abrir, incluso con la sesión vencida).
        var respuesta = await Cliente.GetAsync("version");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var version = await respuesta.Content.ReadFromJsonAsync<VersionAppDto>();
        Assert.That(version!.Version, Is.EqualTo("1.0.0.0"));
        Assert.That(version.UrlApk, Is.Not.Empty);
    }
}
