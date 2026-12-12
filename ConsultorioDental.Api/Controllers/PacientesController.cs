// Controllers/PacientesController.cs
// GET    /api/pacientes?buscar=maría  — lista (con búsqueda opcional)
// GET    /api/pacientes/count         — total (lo usa el resumen de MainPage)
// GET    /api/pacientes/{id}
// POST   /api/pacientes              — crea (201 Created)
// PUT    /api/pacientes/{id}         — edita (200 con el paciente)
// DELETE /api/pacientes/{id}         — baja lógica (Activo = false, 204).
//        No se borra la fila: sus citas y pagos quedan intactos en
//        el historial. La lista (GET) solo muestra los activos.

using ConsultorioDental.Api.Context;
using ConsultorioDental.Api.Data;
using ConsultorioDental.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConsultorioDental.Api.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
public class PacientesController : ControllerBase
{
    private readonly ConsultorioDbContext _db;
    private readonly BitacoraService _bitacora;
    public PacientesController(ConsultorioDbContext db, BitacoraService bitacora)
    {
        _db = db;
        _bitacora = bitacora;
    }

    private static PacienteDto ToDto(Paciente p) => new(
        p.PacienteId, p.Nombre, p.Apellido, p.FechaNacimiento, p.Telefono, p.Email, p.Direccion,
        p.AlertasMedicas, p.Enfermedades, p.Medicamentos);

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PacienteDto>>> Get([FromQuery] string? buscar)
    {
        var query = _db.Pacientes.Where(p => p.Activo);

        // 2026-12-03 (roles, corrección): el Dentista ve a sus
        // pacientes (al menos una cita con él) Y a los pacientes
        // sin citas todavía. Sin esto, un paciente recién dado de
        // alta (por él o por la recepcionista) no le aparecía en
        // Nueva cita y no podía crearle su primera cita. Un
        // paciente sin citas no tiene tratamientos ni pagos que
        // proteger; en cuanto tiene una cita con otro dentista,
        // deja de verse.
        var filtro = AccesoDentista.FiltroDentistaId(User);
        if (filtro.HasValue)
            query = query.Where(p => !p.Citas.Any() || p.Citas.Any(c => c.DentistaId == filtro.Value));

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            query = query.Where(p =>
                (p.Nombre + " " + p.Apellido).Contains(texto) ||
                (p.Telefono ?? "").Contains(texto));
        }

        // ToListAsync primero y el mapeo a DTO después: EF Core no
        // puede traducir ToDto() a SQL.
        var pacientes = await query
            .OrderBy(p => p.Apellido).ThenBy(p => p.Nombre)
            .ToListAsync();

        return Ok(pacientes.Select(ToDto));
    }

    [HttpGet("count")]
    public async Task<ActionResult<int>> Count()
    {
        // 2026-12-03 (roles): el conteo de MainPage cuenta solo
        // los pacientes del Dentista cuando lo es (sus pacientes
        // más los que aún no tienen citas).
        var query = _db.Pacientes.Where(p => p.Activo);
        var filtro = AccesoDentista.FiltroDentistaId(User);
        if (filtro.HasValue)
            query = query.Where(p => !p.Citas.Any() || p.Citas.Any(c => c.DentistaId == filtro.Value));
        return Ok(await query.CountAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PacienteDto>> GetById(int id)
    {
        var paciente = await _db.Pacientes.FindAsync(id);
        if (paciente is null)
            return NotFound();

        // 2026-12-03 (roles): el Dentista no ve pacientes que no
        // son suyos, ni siquiera pidiendo el id directo. Pero sí
        // ve a uno sin citas todavía (recién registrado).
        var filtro = AccesoDentista.FiltroDentistaId(User);
        if (filtro.HasValue
            && await _db.Citas.AnyAsync(c => c.PacienteId == id)
            && !await _db.Citas.AnyAsync(c => c.PacienteId == id && c.DentistaId == filtro.Value))
            return NotFound();
        return Ok(ToDto(paciente));
    }

    // GET /pacientes/{id}/ficha-clinica — la ficha del paciente en
    // una sola llamada (2026-12-03): sus datos, su historia médica,
    // los dientes del odontograma que no están Sanos y sus
    // tratamientos realizados (cada cita con su tratamiento, su
    // precio y lo pagado). Las consultas son proyecciones planas y
    // el armado se hace en memoria, como en ReportesController
    // (GroupBy no traduce en EF Core 8/11).
    [HttpGet("{id:int}/ficha-clinica")]
    public async Task<ActionResult<FichaClinicaDto>> GetFichaClinica(int id)
    {
        var paciente = await _db.Pacientes.FindAsync(id);
        if (paciente is null)
            return NotFound($"No existe el paciente {id}.");

        // 2026-12-03 (roles): la ficha trae tratamientos y pagos;
        // el Dentista no ve la de un paciente que no es suyo. Pero
        // sí ve la de uno sin citas todavía (no tiene nada que
        // proteger y es el que va a atender).
        var filtro = AccesoDentista.FiltroDentistaId(User);
        if (filtro.HasValue
            && await _db.Citas.AnyAsync(c => c.PacienteId == id)
            && !await _db.Citas.AnyAsync(c => c.PacienteId == id && c.DentistaId == filtro.Value))
            return NotFound($"No existe el paciente {id}.");

        var citas = await _db.Citas
            .Where(c => c.PacienteId == id)
            .Select(c => new
            {
                c.CitaId,
                c.FechaHora,
                DentistaNombre = c.Dentista.Nombre + " " + c.Dentista.Apellido,
                Tratamiento = c.CitaTratamientos
                    .Select(ct => ct.Tratamiento.Nombre).FirstOrDefault() ?? c.Motivo ?? string.Empty,
                Precio = c.CitaTratamientos.Sum(ct => (decimal?)ct.Precio * ct.Cantidad) ?? 0m,
                c.Estado,
                Pagado = c.Pagos.Where(p => p.Estado == "Pagado").Sum(p => (decimal?)p.Monto) ?? 0m,
                Dientes = c.CitaDientes.Select(cd => cd.NumeroDiente).ToList()
            })
            .OrderByDescending(c => c.FechaHora)
            .ToListAsync();

        var tratamientos = citas.Select(c => new TratamientoRealizadoDto(
            c.CitaId, c.FechaHora, c.DentistaNombre.Trim(), c.Tratamiento, c.Precio, c.Estado, c.Pagado, c.Dientes))
            .ToList();

        // 2026-12-03 (caras): la ficha muestra cada cara no Sana
        // del diente, así que el DTO trae sus 5 caras.
        var dientesConEstado = await _db.Odontograma
            .Where(o => o.PacienteId == id && o.Estado != "Sano")
            .OrderBy(o => o.NumeroDiente)
            .Select(o => new OdontogramaDto(o.OdontogramaId, o.PacienteId, o.NumeroDiente, o.Estado, o.Notas, o.FechaActualizacion,
                o.Caras.Select(c => new CaraDto(c.Cara, c.Estado)).ToList()))
            .ToListAsync();

        var total = tratamientos.Sum(t => t.Precio);
        var totalPagado = tratamientos.Sum(t => t.Pagado);
        var totalPendiente = Math.Max(0m, total - totalPagado);

        return Ok(new FichaClinicaDto(
            paciente.PacienteId,
            $"{paciente.Nombre} {paciente.Apellido}".Trim(),
            paciente.FechaNacimiento,
            paciente.Telefono,
            paciente.Email,
            paciente.Direccion,
            paciente.AlertasMedicas,
            paciente.Enfermedades,
            paciente.Medicamentos,
            dientesConEstado,
            tratamientos,
            total,
            totalPagado,
            totalPendiente));
    }

    [HttpPost]
    public async Task<ActionResult<PacienteDto>> Post(CrearPacienteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre) || string.IsNullOrWhiteSpace(dto.Apellido))
            return BadRequest("Nombre y Apellido son obligatorios.");

        var paciente = new Paciente
        {
            Nombre = dto.Nombre.Trim(),
            Apellido = dto.Apellido.Trim(),
            FechaNacimiento = dto.FechaNacimiento,
            Telefono = dto.Telefono,
            Email = dto.Email,
            Direccion = dto.Direccion,
            AlertasMedicas = dto.AlertasMedicas,
            Enfermedades = dto.Enfermedades,
            Medicamentos = dto.Medicamentos,
        };

        _db.Pacientes.Add(paciente);
        await _db.SaveChangesAsync();
        await _bitacora.RegistrarAsync("Crear", "Paciente", paciente.PacienteId, $"{paciente.Nombre} {paciente.Apellido}".Trim());

        return CreatedAtAction(nameof(GetById), new { id = paciente.PacienteId }, ToDto(paciente));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PacienteDto>> Put(int id, ActualizarPacienteDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nombre) || string.IsNullOrWhiteSpace(dto.Apellido))
            return BadRequest("Nombre y Apellido son obligatorios.");

        var paciente = await _db.Pacientes.FindAsync(id);
        if (paciente is null)
            return NotFound();

        paciente.Nombre = dto.Nombre.Trim();
        paciente.Apellido = dto.Apellido.Trim();
        paciente.FechaNacimiento = dto.FechaNacimiento;
        paciente.Telefono = dto.Telefono;
        paciente.Email = dto.Email;
        paciente.Direccion = dto.Direccion;
        paciente.AlertasMedicas = dto.AlertasMedicas;
        paciente.Enfermedades = dto.Enfermedades;
        paciente.Medicamentos = dto.Medicamentos;

        await _db.SaveChangesAsync();
        await _bitacora.RegistrarAsync("Editar", "Paciente", paciente.PacienteId, $"{paciente.Nombre} {paciente.Apellido}".Trim());
        return Ok(ToDto(paciente));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var paciente = await _db.Pacientes.FindAsync(id);
        if (paciente is null || !paciente.Activo)
            return NotFound();

        paciente.Activo = false;
        await _db.SaveChangesAsync();
        await _bitacora.RegistrarAsync("Eliminar", "Paciente", paciente.PacienteId, $"{paciente.Nombre} {paciente.Apellido}".Trim());
        return NoContent();
    }
}
