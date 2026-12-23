using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/mesas")]
public class MesasController : ControladorBase
{
    public MesasController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<MesaDto>>> Listar(bool? disponibles)
    {
        IQueryable<Mesa> consulta = Db.Mesas.AsNoTracking();

        if (disponibles.HasValue)
        {
            consulta = consulta.Where(m => m.Estado == disponibles.Value);
        }

        List<Mesa> mesas = await consulta
            .OrderBy(m => m.Numero)
            .ToListAsync();

        return Ok(mesas.Select(m => m.ToDto()).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MesaDto>> Obtener(int id)
    {
        Mesa mesa = await Db.Mesas.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

        if (mesa == null)
        {
            return NoEncontrado("No existe la mesa.");
        }

        return Ok(mesa.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<MesaDto>> Crear(MesaRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsAdmin(usuario))
        {
            return ErrorSoloAdmin();
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos de la mesa." });
        }

        if (request.NumeroMesa < 1 || request.NumeroMesa > 999)
        {
            return BadRequest(new MensajeDto { Mensaje = "El número de mesa debe estar entre 1 y 999." });
        }

        if (request.Capacidad < 1 || request.Capacidad > 50)
        {
            return BadRequest(new MensajeDto { Mensaje = "La capacidad debe estar entre 1 y 50 personas." });
        }

        bool existe = await Db.Mesas.AnyAsync(m => m.Numero == request.NumeroMesa);

        if (existe)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe una mesa con ese número." });
        }

        Mesa mesa = new Mesa
        {
            Numero = request.NumeroMesa,
            Capacidad = request.Capacidad,
            Estado = request.Estado ?? true
        };

        Db.Mesas.Add(mesa);
        await Db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = mesa.Id }, mesa.ToDto());
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<MesaDto>> Editar(int id, MesaRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsAdmin(usuario))
        {
            return ErrorSoloAdmin();
        }

        Mesa mesa = await Db.Mesas.FindAsync(id);

        if (mesa == null)
        {
            return NoEncontrado("No existe la mesa.");
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos de la mesa." });
        }

        if (request.NumeroMesa < 1 || request.NumeroMesa > 999)
        {
            return BadRequest(new MensajeDto { Mensaje = "El número de mesa debe estar entre 1 y 999." });
        }

        if (request.Capacidad < 1 || request.Capacidad > 50)
        {
            return BadRequest(new MensajeDto { Mensaje = "La capacidad debe estar entre 1 y 50 personas." });
        }

        bool existe = await Db.Mesas
            .AnyAsync(m => m.Id != id && m.Numero == request.NumeroMesa);

        if (existe)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe otra mesa con ese número." });
        }

        mesa.Numero = request.NumeroMesa;
        mesa.Capacidad = request.Capacidad;

        if (request.Estado.HasValue)
        {
            mesa.Estado = request.Estado.Value;
        }

        await Db.SaveChangesAsync();

        return Ok(mesa.ToDto());
    }

    [HttpPatch("{id}/estado")]
    public async Task<ActionResult<MesaDto>> CambiarEstado(int id, EstadoMesaRequest request)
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

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Falta indicar el estado de la mesa." });
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            Mesa mesa = await Db.Mesas.FindAsync(id);

            if (mesa == null)
            {
                return NoEncontrado("No existe la mesa.");
            }

            mesa.Estado = request.Estado;
            await Db.SaveChangesAsync();
            await transaccion.CommitAsync();

            return Ok(mesa.ToDto());
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "La mesa fue actualizada por otra persona. Vuelve a intentarlo."
            });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<MensajeDto>> Eliminar(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsAdmin(usuario))
        {
            return ErrorSoloAdmin();
        }

        Mesa mesa = await Db.Mesas.FindAsync(id);

        if (mesa == null)
        {
            return NoEncontrado("No existe la mesa.");
        }

        bool tienePedidos = await Db.PedidosMesas.AnyAsync(pm => pm.MesaId == id);
        bool tieneReservas = await Db.Reservas.AnyAsync(r => r.MesaId == id);

        if (tienePedidos || tieneReservas)
        {
            return Conflict(new MensajeDto { Mensaje = "No puedes borrar la mesa porque tiene pedidos o reservas asociados. " +
                          "Márcala como no disponible."
            });
        }

        Db.Mesas.Remove(mesa);
        await Db.SaveChangesAsync();

        return Ok(new MensajeDto { Mensaje = "Mesa eliminada." });
    }
}
