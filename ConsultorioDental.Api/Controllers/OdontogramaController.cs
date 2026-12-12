// Controllers/OdontogramaController.cs — Odontograma por paciente (2026-12-03)
// GET    /odontograma/paciente/{pacienteId} — los 32 dientes del
//        paciente (numeración FDI), cada uno con sus 5 caras.
//        Los que no tienen registro guardado se devuelven como
//        Sano, con las 5 caras en Sano.
// PUT    /odontograma — guarda o actualiza un diente completo:
//        { pacienteId, numeroDiente, estado, notas }. Pone las
//        5 caras en ese estado.
// PUT    /odontograma/cara — guarda o actualiza UNA cara:
//        { pacienteId, numeroDiente, cara, estado }.
// Estados: Sano, Caries, Obturado, Corona, Endodoncia, Ausente,
// Implante, Fracturado. Dientes FDI: 11-18, 21-28, 31-38, 41-48.
// Caras: Oclusal, Mesial, Distal, Vestibular, Lingual.
// El Estado del diente es el resumen: la primera cara no Sana en
// el orden Oclusal, Mesial, Distal, Vestibular, Lingual (Sano si
// las 5 están Sanas). Cualquier usuario logueado puede
// consultarlo y actualizarlo (el dentista ve el odontograma de
// sus pacientes como parte de sus citas); los reportes globales
// siguen siendo de Admin.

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
public class OdontogramaController : ControllerBase
{
    // Numeración FDI, en el orden en que se dibuja: vista de
    // frente, como ver al paciente. Superior derecha (18-11),
    // superior izquierda (21-28), inferior derecha (48-41),
    // inferior izquierda (31-38). Así los molares quedan en los
    // extremos de cada fila y cada diente superior queda sobre
    // su inferior (18 sobre 48). Antes la fila inferior iba
    // 31-38 y 41-48, al revés que la superior.
    public static readonly int[] DientesFdi =
    {
        18, 17, 16, 15, 14, 13, 12, 11,
        21, 22, 23, 24, 25, 26, 27, 28,
        48, 47, 46, 45, 44, 43, 42, 41,
        31, 32, 33, 34, 35, 36, 37, 38
    };

    // Las 5 caras de la corona, en el orden en que se resumen
    // (la primera no Sana define el Estado del diente) y en el
    // que se dibujan en la app.
    public static readonly string[] CarasValidas =
        { "Oclusal", "Mesial", "Distal", "Vestibular", "Lingual" };

    private static readonly string[] EstadosValidos =
        { "Sano", "Caries", "Obturado", "Corona", "Endodoncia", "Ausente", "Implante", "Fracturado" };

    private readonly ConsultorioDbContext _db;
    private readonly BitacoraService _bitacora;

    public OdontogramaController(ConsultorioDbContext db, BitacoraService bitacora)
    {
        _db = db;
        _bitacora = bitacora;
    }

    // 2026-12-03 (roles, corrección): true si el paciente es del
    // Dentista que llama (tiene al menos una cita con él), si aún
    // no tiene citas con nadie (recién registrado, es el que va a
    // atender) o si quien llama no es Dentista.
    private async Task<bool> EsPacienteDelDentista(int pacienteId)
    {
        var filtro = AccesoDentista.FiltroDentistaId(User);
        return !filtro.HasValue
            || !await _db.Citas.AnyAsync(c => c.PacienteId == pacienteId)
            || await _db.Citas.AnyAsync(c => c.PacienteId == pacienteId && c.DentistaId == filtro.Value);
    }

    // Resumen del diente: la primera cara no Sana en el orden de
    // CarasValidas; Sano si las 5 están Sanas.
    private static string EstadoResumen(IEnumerable<CaraDto> caras)
        => caras.FirstOrDefault(c => c.Estado != "Sano")?.Estado ?? "Sano";

    private static List<CaraDto> CarasCompletas(IEnumerable<CaraDto> guardadas)
    {
        var porCara = guardadas.ToDictionary(c => c.Cara, c => c.Estado);
        return CarasValidas.Select(cara => new CaraDto(cara,
            porCara.TryGetValue(cara, out var estado) ? estado : "Sano")).ToList();
    }

    private static OdontogramaDto ToDto(Odontograma registro, List<CaraDto>? caras = null, string? estadoTratamiento = null)
    {
        var completas = CarasCompletas(caras ?? registro.Caras
            .Select(c => new CaraDto(c.Cara, c.Estado)));
        return new OdontogramaDto(registro.OdontogramaId, registro.PacienteId,
            registro.NumeroDiente, registro.Estado, registro.Notas,
            registro.FechaActualizacion, completas, estadoTratamiento);
    }

    // 2026-12-04 (puntos dorado/plateado): el diente se marca
    // según su tratamiento: "Atendido" si el tratamiento ya se
    // hizo, "Pendiente" si está programado o hace falta, null si
    // no hay nada. Atendido manda sobre Pendiente.
    // Atendido: el diente está en CitaDientes de una cita
    // Completada, o su Estado registrado ya ES un tratamiento
    // (Obturado, Corona, Endodoncia, Implante).
    // Pendiente: el diente está en CitaDientes de una cita
    // Programada o Confirmada, o su Estado es una condición que
    // pide tratamiento (Caries, Fracturado).
    // Una cita Cancelada o con NoAsistio no cuenta para nada.
    private static bool EsEstadoTratamiento(string estado)
        => estado is "Obturado" or "Corona" or "Endodoncia" or "Implante";

    private static bool EsEstadoPendiente(string estado)
        => estado is "Caries" or "Fracturado";

    private async Task<string?> EstadoTratamientoAsync(int pacienteId, int numeroDiente)
    {
        if (await _db.CitaDientes.AnyAsync(cd => cd.Cita.PacienteId == pacienteId
            && cd.NumeroDiente == numeroDiente
            && cd.Cita.Estado == "Completada"))
            return "Atendido";
        var estado = await _db.Odontograma
            .Where(o => o.PacienteId == pacienteId && o.NumeroDiente == numeroDiente)
            .Select(o => o.Estado)
            .FirstOrDefaultAsync();
        if (estado is not null && EsEstadoTratamiento(estado))
            return "Atendido";
        if (await _db.CitaDientes.AnyAsync(cd => cd.Cita.PacienteId == pacienteId
            && cd.NumeroDiente == numeroDiente
            && (cd.Cita.Estado == "Programada" || cd.Cita.Estado == "Confirmada")))
            return "Pendiente";
        if (estado is not null && EsEstadoPendiente(estado))
            return "Pendiente";
        return null;
    }

    [HttpGet("paciente/{pacienteId:int}")]
    public async Task<ActionResult<IEnumerable<OdontogramaDto>>> GetPorPaciente(int pacienteId)
    {
        if (!await _db.Pacientes.AnyAsync(p => p.PacienteId == pacienteId))
            return NotFound($"No existe el paciente {pacienteId}.");

        // 2026-12-03 (roles): el Dentista ve el odontograma solo
        // de sus pacientes, igual que la ficha y el detalle.
        if (!await EsPacienteDelDentista(pacienteId))
            return NotFound($"No existe el paciente {pacienteId}.");

        var guardados = await _db.Odontograma
            .Include(o => o.Caras)
            .Where(o => o.PacienteId == pacienteId)
            .ToDictionaryAsync(o => o.NumeroDiente);

        // 2026-12-04 (puntos dorado/plateado): dientes con cita
        // Completada (atendidos) y con cita Programada/Confirmada
        // (pendientes). Cancelada y NoAsistio no cuentan.
        var atendidos = await _db.CitaDientes
            .Where(cd => cd.Cita.PacienteId == pacienteId && cd.Cita.Estado == "Completada")
            .Select(cd => cd.NumeroDiente)
            .Distinct()
            .ToListAsync();
        var pendientes = await _db.CitaDientes
            .Where(cd => cd.Cita.PacienteId == pacienteId
                && (cd.Cita.Estado == "Programada" || cd.Cita.Estado == "Confirmada"))
            .Select(cd => cd.NumeroDiente)
            .Distinct()
            .ToListAsync();
        var atendidosSet = atendidos.ToHashSet();
        var pendientesSet = pendientes.ToHashSet();

        string? EstadoTratamientoDe(int numero, string estado)
        {
            if (atendidosSet.Contains(numero) || EsEstadoTratamiento(estado))
                return "Atendido";
            if (pendientesSet.Contains(numero) || EsEstadoPendiente(estado))
                return "Pendiente";
            return null;
        }

        // Los 32 dientes, con Sano por defecto en los que no tienen
        // registro guardado (no se crea ninguna fila por ellos).
        var dientes = DientesFdi.Select(numero =>
        {
            if (guardados.TryGetValue(numero, out var registro))
                return ToDto(registro, estadoTratamiento: EstadoTratamientoDe(numero, registro.Estado));
            return new OdontogramaDto(0, pacienteId, numero, "Sano", null,
                DateTime.UtcNow, CarasValidas.Select(c => new CaraDto(c, "Sano")).ToList(),
                EstadoTratamientoDe(numero, "Sano"));
        });
        return Ok(dientes);
    }

    [HttpPut]
    public async Task<ActionResult<OdontogramaDto>> ActualizarDiente([FromBody] ActualizarDienteDto dto)
    {
        if (!await _db.Pacientes.AnyAsync(p => p.PacienteId == dto.PacienteId))
            return BadRequest($"No existe el paciente {dto.PacienteId}.");

        // 2026-12-03 (roles): el Dentista edita el odontograma
        // solo de sus pacientes.
        if (!await EsPacienteDelDentista(dto.PacienteId))
            return NotFound($"No existe el paciente {dto.PacienteId}.");

        if (!DientesFdi.Contains(dto.NumeroDiente))
            return BadRequest($"Número de diente no válido: {dto.NumeroDiente}. Usa numeración FDI (11-18, 21-28, 31-38, 41-48).");

        if (!EstadosValidos.Contains(dto.Estado))
            return BadRequest($"Estado no válido. Usa: {string.Join(", ", EstadosValidos)}.");

        var registro = await _db.Odontograma
            .Include(o => o.Caras)
            .FirstOrDefaultAsync(o => o.PacienteId == dto.PacienteId && o.NumeroDiente == dto.NumeroDiente);

        if (registro is null)
        {
            registro = new Odontograma
            {
                PacienteId = dto.PacienteId,
                NumeroDiente = dto.NumeroDiente,
                Estado = dto.Estado,
                Notas = dto.Notas,
                FechaActualizacion = DateTime.UtcNow
            };
            _db.Odontograma.Add(registro);
            await _db.SaveChangesAsync();
        }
        else
        {
            registro.Estado = dto.Estado;
            registro.Notas = dto.Notas;
            registro.FechaActualizacion = DateTime.UtcNow;
        }

        // Todo el diente en ese estado: las 5 caras igual.
        foreach (var cara in CarasValidas)
        {
            var guardada = registro.Caras.FirstOrDefault(c => c.Cara == cara);
            if (guardada is null)
                registro.Caras.Add(new OdontogramaCara { OdontogramaId = registro.OdontogramaId, Cara = cara, Estado = dto.Estado });
            else
                guardada.Estado = dto.Estado;
        }

        await _db.SaveChangesAsync();
        await _bitacora.RegistrarAsync("Editar", "Odontograma", dto.PacienteId,
            $"Diente {dto.NumeroDiente} → {dto.Estado}");

        return Ok(ToDto(registro, estadoTratamiento: await EstadoTratamientoAsync(dto.PacienteId, dto.NumeroDiente)));
    }

    [HttpPut("cara")]
    public async Task<ActionResult<OdontogramaDto>> ActualizarCara([FromBody] ActualizarCaraDto dto)
    {
        if (!await _db.Pacientes.AnyAsync(p => p.PacienteId == dto.PacienteId))
            return BadRequest($"No existe el paciente {dto.PacienteId}.");

        // 2026-12-03 (roles): igual que el diente completo.
        if (!await EsPacienteDelDentista(dto.PacienteId))
            return NotFound($"No existe el paciente {dto.PacienteId}.");

        if (!DientesFdi.Contains(dto.NumeroDiente))
            return BadRequest($"Número de diente no válido: {dto.NumeroDiente}. Usa numeración FDI (11-18, 21-28, 31-38, 41-48).");

        if (!CarasValidas.Contains(dto.Cara))
            return BadRequest($"Cara no válida. Usa: {string.Join(", ", CarasValidas)}.");

        if (!EstadosValidos.Contains(dto.Estado))
            return BadRequest($"Estado no válido. Usa: {string.Join(", ", EstadosValidos)}.");

        var registro = await _db.Odontograma
            .Include(o => o.Caras)
            .FirstOrDefaultAsync(o => o.PacienteId == dto.PacienteId && o.NumeroDiente == dto.NumeroDiente);

        if (registro is null)
        {
            registro = new Odontograma
            {
                PacienteId = dto.PacienteId,
                NumeroDiente = dto.NumeroDiente,
                Estado = dto.Estado,
                FechaActualizacion = DateTime.UtcNow
            };
            _db.Odontograma.Add(registro);
            await _db.SaveChangesAsync();
        }

        var caraGuardada = registro.Caras.FirstOrDefault(c => c.Cara == dto.Cara);
        if (caraGuardada is null)
            registro.Caras.Add(new OdontogramaCara { OdontogramaId = registro.OdontogramaId, Cara = dto.Cara, Estado = dto.Estado });
        else
            caraGuardada.Estado = dto.Estado;

        // Las notas son del diente, no de la cara: si vienen, se
        // guardan con la cara para no obligar a otra llamada.
        if (dto.Notas is not null)
            registro.Notas = dto.Notas;

        // El resumen del diente cambia con sus caras.
        var carasActuales = CarasCompletas(registro.Caras.Select(c => new CaraDto(c.Cara, c.Estado)));
        registro.Estado = EstadoResumen(carasActuales);
        registro.FechaActualizacion = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _bitacora.RegistrarAsync("Editar", "Odontograma", dto.PacienteId,
            $"Diente {dto.NumeroDiente}, cara {dto.Cara} → {dto.Estado}");

        return Ok(ToDto(registro, estadoTratamiento: await EstadoTratamientoAsync(dto.PacienteId, dto.NumeroDiente)));
    }
}
