using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/caja/turnos")]
public class CajaTurnosController : ControladorBase
{
    public CajaTurnosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<CajaTurnoDto>>> Listar(string estado, DateTime? desde, DateTime? hasta)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        IQueryable<CajaTurno> consulta = ConsultaCajas();

        if (!EsAdmin(usuario))
        {
            consulta = consulta.Where(c => c.EmpleadoId == usuario.Id);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            string estadoNormalizado = estado.Trim();

            if (estadoNormalizado != "Abierta" && estadoNormalizado != "Cerrada")
            {
                return BadRequest(new MensajeDto { Mensaje = "El estado debe ser Abierta o Cerrada." });
            }

            bool abierta = estadoNormalizado == "Abierta";
            consulta = consulta.Where(c => c.Estado == abierta);
        }

        if (desde.HasValue)
        {
            consulta = consulta.Where(c => c.FechaApertura >= desde.Value);
        }

        if (hasta.HasValue)
        {
            consulta = consulta.Where(c => c.FechaApertura <= hasta.Value);
        }

        List<CajaTurno> cajas = await consulta
            .OrderByDescending(c => c.FechaApertura)
            .ThenByDescending(c => c.Id)
            .ToListAsync();

        return Ok(cajas.Select(c => c.ToDto()).ToList());
    }

    [HttpGet("abierto")]
    public async Task<ActionResult<CajaTurnoDto>> Abierto()
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        CajaTurno caja = await ConsultaCajas()
            .FirstOrDefaultAsync(c => c.EmpleadoId == usuario.Id && c.Estado);

        if (caja == null && EsAdmin(usuario))
        {
            caja = await ConsultaCajas()
                .Where(c => c.Estado)
                .OrderByDescending(c => c.FechaApertura)
                .ThenByDescending(c => c.Id)
                .FirstOrDefaultAsync();
        }

        if (caja == null)
        {
            return Ok(null);
        }

        return Ok(caja.ToDto());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CajaTurnoDto>> Obtener(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        CajaTurno caja = await ConsultaCajas().FirstOrDefaultAsync(c => c.Id == id);

        if (caja == null)
        {
            return NoEncontrado("No existe el turno de caja.");
        }

        if (!EsAdmin(usuario) && caja.EmpleadoId != usuario.Id)
        {
            return ErrorProhibido("No puedes ver el turno de caja de otra persona.");
        }

        return Ok(caja.ToDto());
    }

    [HttpPost("abrir")]
    public async Task<ActionResult<CajaTurnoDto>> Abrir(AbrirCajaRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        if (request == null || request.MontoInicial < 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El monto inicial no puede ser negativo." });
        }

        bool yaAbierta = await Db.CajasTurnos
            .AnyAsync(c => c.EmpleadoId == usuario.Id && c.Estado);

        if (yaAbierta)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya tienes una caja abierta." });
        }

        CajaTurno caja = new CajaTurno
        {
            EmpleadoId = usuario.Id,
            FechaApertura = Reloj.Ahora(),
            MontoApertura = Math.Round(request.MontoInicial, 2),
            Estado = true
        };

        Db.CajasTurnos.Add(caja);

        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya tienes una caja abierta." });
        }

        CajaTurno creada = await ConsultaCajas()
            .AsNoTracking()
            .FirstAsync(c => c.Id == caja.Id);

        return StatusCode(201, creada.ToDto());
    }

    [HttpPatch("{id}/cerrar")]
    public async Task<ActionResult<CajaTurnoDto>> Cerrar(int id, CerrarCajaRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        CajaTurno caja = await ConsultaCajas().FirstOrDefaultAsync(c => c.Id == id);

        if (caja == null)
        {
            return NoEncontrado("No existe el turno de caja.");
        }

        if (!EsAdmin(usuario) && caja.EmpleadoId != usuario.Id)
        {
            return ErrorProhibido("No puedes cerrar el turno de caja de otra persona.");
        }

        if (!caja.Estado)
        {
            return BadRequest(new MensajeDto { Mensaje = "La caja ya está cerrada." });
        }

        if (request == null || request.MontoFinalDeclarado < 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El monto final no puede ser negativo." });
        }

        caja.FechaCierre = Reloj.Ahora();
        caja.MontoCierre = Math.Round(request.MontoFinalDeclarado, 2);
        caja.Estado = false;

        await Db.SaveChangesAsync();

        return Ok(caja.ToDto());
    }

    private IQueryable<CajaTurno> ConsultaCajas()
    {
        return Db.CajasTurnos
            .Include(c => c.Empleado)
                .ThenInclude(e => e.User)
            .Include(c => c.Pagos)
                .ThenInclude(p => p.DetallePagos)
            .AsSplitQuery();
    }
}
