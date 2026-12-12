// FichaClinicaTests.cs — Ficha clínica del paciente (2026-12-03).
// GET /pacientes/{id}/ficha-clinica devuelve sus datos, su historia
// médica, los dientes del odontograma que no están Sanos y sus
// tratamientos realizados con precio y lo pagado.

using ConsultorioDental.Api.Data;
using NUnit.Framework;
using System.Net;
using System.Net.Http.Json;

namespace ConsultorioDental.Api.Tests;

public class FichaClinicaTests : ApiTestBase
{
    [Test]
    public async Task Ficha_PacienteDeLaSemilla_TraeSuCitaSinPrecio()
    {
        await AutenticarComoAdminAsync();

        // La semilla tiene 1 cita para la paciente 1, sin
        // tratamiento ni pagos.
        var respuesta = await Cliente.GetAsync("pacientes/1/ficha-clinica");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var ficha = await respuesta.Content.ReadFromJsonAsync<FichaClinicaDto>();
        Assert.That(ficha!.NombreCompleto, Is.EqualTo("María López"));
        Assert.That(ficha.Tratamientos, Has.Count.EqualTo(1));
        Assert.That(ficha.Total, Is.EqualTo(0m));
        Assert.That(ficha.TotalPendiente, Is.EqualTo(0m));
        Assert.That(ficha.DientesConEstado, Is.Empty);
    }

    [Test]
    public async Task Ficha_ConTratamientoYPago_TotalesCorrectos()
    {
        await AutenticarComoAdminAsync();

        // Cita con Limpieza dental ($800) en los dientes 16 y 17.
        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Completada",
            Motivo: "Limpieza dental",
            Notas: null,
            TratamientoId: 1,
            Dientes: new List<int> { 16, 17 }));
        var cita = await creada.Content.ReadFromJsonAsync<CitaDto>();

        var pago = await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: cita!.CitaId, Monto: 800m, MetodoPago: "Efectivo", Estado: "Pagado"));
        Assert.That(pago.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var respuesta = await Cliente.GetAsync("pacientes/1/ficha-clinica");
        var ficha = await respuesta.Content.ReadFromJsonAsync<FichaClinicaDto>();
        var tratamiento = ficha!.Tratamientos.Single(t => t.CitaId == cita.CitaId);
        Assert.That(tratamiento.Tratamiento, Is.EqualTo("Limpieza dental"));
        Assert.That(tratamiento.Precio, Is.EqualTo(800m));
        Assert.That(tratamiento.Pagado, Is.EqualTo(800m));
        Assert.That(tratamiento.Dientes, Is.EqualTo(new List<int> { 16, 17 }));
        Assert.That(ficha.Total, Is.EqualTo(800m));
        Assert.That(ficha.TotalPagado, Is.EqualTo(800m));
        Assert.That(ficha.TotalPendiente, Is.EqualTo(0m));
    }

    [Test]
    public async Task Ficha_PagoParcial_PendienteEsLaDiferencia()
    {
        await AutenticarComoAdminAsync();

        var creada = await Cliente.PostAsJsonAsync("citas", new CrearCitaDto(
            PacienteId: 1,
            DentistaId: 1,
            FechaHora: DateTime.Today.AddHours(14),
            DuracionMinutos: 45,
            Estado: "Completada",
            Motivo: "Limpieza dental",
            Notas: null,
            TratamientoId: 1));
        var cita = await creada.Content.ReadFromJsonAsync<CitaDto>();

        await Cliente.PostAsJsonAsync("pagos", new CrearPagoDto(
            CitaId: cita!.CitaId, Monto: 300m, MetodoPago: "Efectivo", Estado: "Pagado"));

        var respuesta = await Cliente.GetAsync("pacientes/1/ficha-clinica");
        var ficha = await respuesta.Content.ReadFromJsonAsync<FichaClinicaDto>();
        Assert.That(ficha!.Total, Is.EqualTo(800m));
        Assert.That(ficha.TotalPagado, Is.EqualTo(300m));
        Assert.That(ficha.TotalPendiente, Is.EqualTo(500m));
    }

    [Test]
    public async Task Ficha_DienteConCaries_ApareceEnDientesConEstado()
    {
        await AutenticarComoAdminAsync();

        await Cliente.PutAsJsonAsync("odontograma",
            new ActualizarDienteDto(1, 16, "Caries", null));

        var respuesta = await Cliente.GetAsync("pacientes/1/ficha-clinica");
        var ficha = await respuesta.Content.ReadFromJsonAsync<FichaClinicaDto>();
        Assert.That(ficha!.DientesConEstado, Has.Count.EqualTo(1));
        Assert.That(ficha.DientesConEstado[0].NumeroDiente, Is.EqualTo(16));
        Assert.That(ficha.DientesConEstado[0].Estado, Is.EqualTo("Caries"));
    }

    [Test]
    public async Task Ficha_HistoriaMedica_SeGuardaYSeDevuelve()
    {
        await AutenticarComoAdminAsync();

        var actualizado = await Cliente.PutAsJsonAsync("pacientes/1", new ActualizarPacienteDto(
            Nombre: "María",
            Apellido: "López",
            FechaNacimiento: new DateTime(1990, 5, 12),
            Telefono: "555-1001",
            Email: null,
            Direccion: null,
            AlertasMedicas: "Alergia a la penicilina",
            Enfermedades: "Diabetes",
            Medicamentos: "Metformina"));
        Assert.That(actualizado.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var respuesta = await Cliente.GetAsync("pacientes/1/ficha-clinica");
        var ficha = await respuesta.Content.ReadFromJsonAsync<FichaClinicaDto>();
        Assert.That(ficha!.AlertasMedicas, Is.EqualTo("Alergia a la penicilina"));
        Assert.That(ficha.Enfermedades, Is.EqualTo("Diabetes"));
        Assert.That(ficha.Medicamentos, Is.EqualTo("Metformina"));
    }

    [Test]
    public async Task Ficha_PacienteInexistente_Devuelve404()
    {
        await AutenticarComoAdminAsync();

        var respuesta = await Cliente.GetAsync("pacientes/999/ficha-clinica");
        Assert.That(respuesta.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
