// CitaDientesTests.cs — Dientes de la cita (2026-12-03).
// POST /citas acepta la lista de dientes (FDI) y GET la devuelve;
// PUT la reemplaza completa.

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

public class CitaDientesTests : ApiTestBase
{
    [Test]
    public async Task Cita_ConDientes_SeGuardanYSeDevuelven()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Programada",
            Motivo: "Limpieza dental",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 16, 17 }));
        Assert.That(creada.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var cita = await creada.Content.ReadFromJsonAsync<CitaDto>();
        Assert.That(cita!.Dientes, Is.EqualTo(new List<int> { 16, 17 }));

        var leida = await Cliente.GetAsync($"citas/{cita.CitaId}");
        var dto = await leida.Content.ReadFromJsonAsync<CitaDto>();
        Assert.That(dto!.Dientes, Is.EqualTo(new List<int> { 16, 17 }));
    }

    [Test]
    public async Task Cita_SinDientes_DevuelveListaVacia()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Programada",
            Motivo: "Revisión general",
            Notas: null,
            TratamientoId: 2));
        var cita = await creada.Content.ReadFromJsonAsync<CitaDto>();
        Assert.That(cita!.Dientes, Is.Empty);
    }

    [Test]
    public async Task Cita_DienteInvalido_Devuelve400()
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
            TratamientoId: 1,
            Dientes: new List<int> { 99 }));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Cita_EditarDientes_ReemplazaLaLista()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Programada",
            Motivo: "Limpieza dental",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 16, 17 }));
        var cita = await creada.Content.ReadFromJsonAsync<CitaDto>();

        var actualizada = await Cliente.PutAsJsonAsync($"citas/{cita!.CitaId}", new ActualizarCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Programada",
            Motivo: "Limpieza dental",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 11 }));
        Assert.That(actualizada.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var dto = await actualizada.Content.ReadFromJsonAsync<CitaDto>();
        Assert.That(dto!.Dientes, Is.EqualTo(new List<int> { 11 }));
    }
}
