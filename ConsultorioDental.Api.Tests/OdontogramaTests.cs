// OdontogramaTests.cs — Odontograma por paciente (2026-12-03).
// GET devuelve los 32 dientes (FDI) con Sano por defecto; PUT
// guarda o actualiza un diente.

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

public class OdontogramaTests : ApiTestBase
{
    [Test]
    public async Task Odontograma_PacienteNuevo_Devuelve32DientesSanos()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes, Has.Count.EqualTo(32));
        Assert.That(dientes!.All(d => d.Estado == "Sano"), Is.True);
        Assert.That(dientes.Select(d => d.NumeroDiente), Does.Contain(11));
        Assert.That(dientes.Select(d => d.NumeroDiente), Does.Contain(48));
    }

    [Test]
    public async Task Odontograma_OrdenFdi_VistaDeFrente()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        // Vista de frente, como ver al paciente: arriba 18-11 y
        // 21-28; abajo 48-41 y 31-38, con los molares en los
        // extremos de cada fila.
        Assert.That(dientes!.Select(d => d.NumeroDiente), Is.EqualTo(new[]
        {
            18, 17, 16, 15, 14, 13, 12, 11,
            21, 22, 23, 24, 25, 26, 27, 28,
            48, 47, 46, 45, 44, 43, 42, 41,
            31, 32, 33, 34, 35, 36, 37, 38
        }));
    }

    [Test]
    public async Task Odontograma_ActualizarDiente_SeReflejaEnGet()
    {
        await AutenticarComoAdminAsync();

        var actualizado = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Caries", "Caries en la cara oclusal"));
        Assert.That(actualizado.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var dto = await actualizado.Content.ReadFromJsonAsync<OdontogramaDto>();
        Assert.That(dto!.Estado, Is.EqualTo("Caries"));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        var diente16 = dientes!.Single(d => d.NumeroDiente == 16);
        Assert.That(diente16.Estado, Is.EqualTo("Caries"));
        Assert.That(diente16.Notas, Is.EqualTo("Caries en la cara oclusal"));
        Assert.That(dientes.Count(d => d.Estado != "Sano"), Is.EqualTo(1));
    }

    [Test]
    public async Task Odontograma_ActualizarDosVeces_ActualizaNoDuplica()
    {
        await AutenticarComoAdminAsync();

        await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Caries", null));
        var segunda = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Obturado", "Obturación realizada"));
        Assert.That(segunda.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes, Has.Count.EqualTo(32));
        Assert.That(dientes!.Single(d => d.NumeroDiente == 16).Estado, Is.EqualTo("Obturado"));
    }

    [Test]
    public async Task Odontograma_NumeroInvalido_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 99, "Caries", null));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Odontograma_EstadoInvalido_Devuelve400()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Roto", null));
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    // 2026-12-04 (dientes tratados): el odontograma marca con
    // EstadoTratamiento: "Atendido" si el diente aparece en
    // CitaDientes de una cita Completada (o su Estado ya es un
    // tratamiento), "Pendiente" si aparece en una cita
    // Programada/Confirmada (o su Estado es Caries/Fracturado),
    // null si no hay nada. Atendido manda sobre Pendiente.
    [Test]
    public async Task Odontograma_DienteConCitaProgramada_Pendiente()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Programada",
            Motivo: "Limpieza",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 16 }));
        Assert.That(creada.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes!.Single(d => d.NumeroDiente == 16).EstadoTratamiento, Is.EqualTo("Pendiente"));
        Assert.That(dientes!.Single(d => d.NumeroDiente == 17).EstadoTratamiento, Is.Null);
    }

    [Test]
    public async Task Odontograma_DienteConCitaCompletada_Atendido()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Completada",
            Motivo: "Obturación",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 26 }));
        Assert.That(creada.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes!.Single(d => d.NumeroDiente == 26).EstadoTratamiento, Is.EqualTo("Atendido"));
    }

    [Test]
    public async Task Odontograma_DienteSoloEnCitaCancelada_NoMarcado()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Cancelada",
            Motivo: "Cancelada por el paciente",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 17 }));
        Assert.That(creada.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes!.Single(d => d.NumeroDiente == 17).EstadoTratamiento, Is.Null);
    }

    // 2026-12-04 (punto dorado, corrección): un diente con
    // Estado Obturado se marca aunque ninguna cita haya
    // seleccionado dientes; Caries no es un tratamiento y no
    // se marca.
    [Test]
    public async Task Odontograma_DienteObturadoSinCita_Atendido()
    {
        await AutenticarComoAdminAsync();

        var actualizado = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Obturado", "Obturación realizada"));
        Assert.That(actualizado.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes!.Single(d => d.NumeroDiente == 16).EstadoTratamiento, Is.EqualTo("Atendido"));
        Assert.That(dientes!.Single(d => d.NumeroDiente == 17).EstadoTratamiento, Is.Null);
    }

    [Test]
    public async Task Odontograma_DienteConCariesSinCita_Pendiente()
    {
        await AutenticarComoAdminAsync();

        var actualizado = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Caries", "Caries en la cara oclusal"));
        Assert.That(actualizado.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes!.Single(d => d.NumeroDiente == 16).EstadoTratamiento, Is.EqualTo("Pendiente"));
    }

    // Precedencia: una cita Completada manda sobre un Estado
    // de Caries (el diente ya se atendió, aunque siga marcado
    // con Caries en el odontograma).
    [Test]
    public async Task Odontograma_DienteConCitaCompletadaYCaries_Atendido()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Completada",
            Motivo: "Obturación",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 16 }));
        Assert.That(creada.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var actualizado = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Caries", "Caries en la cara oclusal"));
        Assert.That(actualizado.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var respuesta = await Cliente.GetAsync("odontograma/paciente/1");
        var dientes = await respuesta.Content.ReadFromJsonAsync<List<OdontogramaDto>>();
        Assert.That(dientes!.Single(d => d.NumeroDiente == 16).EstadoTratamiento, Is.EqualTo("Atendido"));
    }

    [Test]
    public async Task Odontograma_PacienteInexistente_Devuelve404EnGetY400EnPut()
    {
        await AutenticarComoAdminAsync();

        var get = await Cliente.GetAsync("odontograma/paciente/999");
        Assert.That(get.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        var put = await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(999, 16, "Caries", null));
        Assert.That(put.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
