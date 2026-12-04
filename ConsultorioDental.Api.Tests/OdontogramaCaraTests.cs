// OdontogramaCaraTests.cs — Caras del diente (2026-12-03).
// Cada diente tiene 5 caras (Oclusal, Mesial, Distal, Vestibular,
// Lingual), cada una con su propio estado. El Estado del diente
// es el resumen: la primera cara no Sana en ese orden.

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

public class OdontogramaCaraTests : ApiTestBase
{
    [Test]
    public async Task Cara_PacienteNuevo_Devuelve5CarasSanasPorDiente()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        var diente16 = dientes!.Single(d => d.NumeroDiente == 16);
        Assert.That(diente16.Caras, Has.Count.EqualTo(5));
        Assert.That(diente16.Caras!.Select(c => c.Cara),
            Is.EqualTo(new[] { "Oclusal", "Mesial", "Distal", "Vestibular", "Lingual" }));
        Assert.That(diente16.Caras.All(c => c.Estado == "Sano"), Is.True);
    }

    [Test]
    public async Task Cara_ActualizarUnaCara_SoloEsaCaraCambia()
    {
        await AutenticarComoAdminAsync();

        var actualizado = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Oclusal", "Caries"));
        Assert.That(actualizado.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var dto = await actualizado.Content.ReadFromJsonAsync<OdontogramaDto>();
        Assert.That(dto!.Estado, Is.EqualTo("Caries"));
        Assert.That(dto.Caras!.Single(c => c.Cara == "Oclusal").Estado, Is.EqualTo("Caries"));
        Assert.That(dto.Caras.Where(c => c.Cara != "Oclusal").All(c => c.Estado == "Sano"), Is.True);

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        var diente16 = dientes!.Single(d => d.NumeroDiente == 16);
        Assert.That(diente16.Estado, Is.EqualTo("Caries"));
        Assert.That(diente16.Caras!.Single(c => c.Cara == "Oclusal").Estado, Is.EqualTo("Caries"));
    }

    [Test]
    public async Task Cara_DosCaras_EstadoResumenEsLaPrimeraNoSana()
    {
        await AutenticarComoAdminAsync();

        // Vestibular primero (Obturado), luego Oclusal (Caries):
        // el resumen es Oclusal porque va antes en el orden.
        await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Vestibular", "Obturado"));
        var actualizado = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Oclusal", "Caries"));
        var dto = await actualizado.Content.ReadFromJsonAsync<OdontogramaDto>();
        Assert.That(dto!.Estado, Is.EqualTo("Caries"));
        Assert.That(dto.Caras!.Single(c => c.Cara == "Vestibular").Estado, Is.EqualTo("Obturado"));
        Assert.That(dto.Caras.Single(c => c.Cara == "Oclusal").Estado, Is.EqualTo("Caries"));
    }

    [Test]
    public async Task Cara_VolverASano_ElDienteVuelveASano()
    {
        await AutenticarComoAdminAsync();

        await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Oclusal", "Caries"));
        var actualizado = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Oclusal", "Sano"));
        var dto = await actualizado.Content.ReadFromJsonAsync<OdontogramaDto>();
        Assert.That(dto!.Estado, Is.EqualTo("Sano"));
        Assert.That(dto.Caras!.All(c => c.Estado == "Sano"), Is.True);
    }

    [Test]
    public async Task Cara_ActualizarDienteCompleto_PoneLas5Caras()
    {
        await AutenticarComoAdminAsync();

        var actualizado = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Obturado", null));
        var dto = await actualizado.Content.ReadFromJsonAsync<OdontogramaDto>();
        Assert.That(dto!.Estado, Is.EqualTo("Obturado"));
        Assert.That(dto.Caras!.All(c => c.Estado == "Obturado"), Is.True);
    }

    [Test]
    public async Task Cara_ConNotas_LasNotasSeGuardanEnElDiente()
    {
        await AutenticarComoAdminAsync();

        var actualizado = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Mesial", "Caries", "Sensibilidad al frío"));
        var dto = await actualizado.Content.ReadFromJsonAsync<OdontogramaDto>();
        Assert.That(dto!.Notas, Is.EqualTo("Sensibilidad al frío"));
        Assert.That(dto.Caras!.Single(c => c.Cara == "Mesial").Estado, Is.EqualTo("Caries"));
    }

    [Test]
    public async Task Cara_CaraInvalida_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Frontal", "Caries"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Cara_EstadoInvalido_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 16, "Oclusal", "Roto"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Cara_DienteInvalido_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(1, 99, "Oclusal", "Caries"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Cara_PacienteInexistente_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("odontograma/cara",
            new ActualizarCaraDto(999, 16, "Oclusal", "Caries"));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
