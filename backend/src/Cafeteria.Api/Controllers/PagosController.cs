using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/pagos")]
public class PagosController : ControladorBase
{
    public PagosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet("metodos")]
    public async Task<ActionResult<List<MetodoPagoDto>>> Metodos()
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        List<MetodoPagoDto> metodos = await Db.MetodosPago
            .AsNoTracking()
            .OrderBy(m => m.Nombre)
            .Select(m => new MetodoPagoDto
            {
                Id = m.Id,
                Nombre = m.Nombre,
                Descripcion = m.Descripcion ?? ""
            })
            .ToListAsync();

        return Ok(metodos);
    }

    [HttpGet]
    public async Task<ActionResult<List<PagoDto>>> Listar(int? pedidoId)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        IQueryable<Pago> consulta = ConsultaPagos();

        if (!EsPersonal(usuario))
        {
            consulta = consulta.Where(p => p.Pedido.IdCliente == usuario.Id);
        }

        if (pedidoId.HasValue)
        {
            consulta = consulta.Where(p => p.PedidoId == pedidoId.Value);
        }

        List<Pago> pagos = await consulta
            .OrderByDescending(p => p.FechaPago)
            .ThenByDescending(p => p.Id)
            .ToListAsync();

        return Ok(pagos.Select(p => p.ToDto()).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PagoDto>> Obtener(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        Pago pago = await ConsultaPagos().FirstOrDefaultAsync(p => p.Id == id);

        if (pago == null)
        {
            return NoEncontrado("No existe el pago.");
        }

        if (!EsPersonal(usuario) && pago.Pedido.IdCliente != usuario.Id)
        {
            return ErrorProhibido("No puedes ver el pago de otra persona.");
        }

        return Ok(pago.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<PagoDto>> Crear(PagoRequest request)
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

        if (request == null || request.PedidoId <= 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "Falta indicar el pedido." });
        }

        if (request.Detalles == null || request.Detalles.Count == 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El pago debe tener al menos un detalle." });
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        Pedido pedido = await Db.Pedidos
            .Include(p => p.Estado)
            .Include(p => p.Pagos)
                .ThenInclude(pg => pg.DetallePagos)
            .FirstOrDefaultAsync(p => p.Id == request.PedidoId);

        if (pedido == null)
        {
            return NoEncontrado("No existe el pedido.");
        }

        string estadoActual = pedido.Estado?.Nombre ?? "";

        if (estadoActual == "Cancelado")
        {
            return BadRequest(new MensajeDto { Mensaje = "No se puede pagar un pedido cancelado." });
        }

        if (estadoActual == "Pagado")
        {
            return Conflict(new MensajeDto { Mensaje = "El pedido ya está pagado." });
        }

        if (estadoActual != "Entregado")
        {
            return BadRequest(new MensajeDto
            {
                Mensaje = "Solo se puede registrar el pago de un pedido entregado. Estado actual: " +
                    (estadoActual.Length > 0 ? estadoActual : "desconocido") + "."
            });
        }

        decimal pagado = pedido.Pagos
            .Where(p => p.Estado)
            .Sum(p => p.DetallePagos.Sum(d => d.Monto));

        decimal saldo = Math.Round(pedido.Total - pagado, 2);

        if (saldo <= 0)
        {
            return Conflict(new MensajeDto { Mensaje = "El pedido ya está pagado." });
        }

        CajaTurno caja;

        if (request.TurnoCajaId.HasValue)
        {
            caja = await Db.CajasTurnos
                .FirstOrDefaultAsync(c => c.Id == request.TurnoCajaId.Value);

            if (caja == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "La caja indicada no existe." });
            }

            if (!caja.Estado)
            {
                return BadRequest(new MensajeDto { Mensaje = "La caja indicada está cerrada." });
            }

            if (!EsAdmin(usuario) && caja.EmpleadoId != usuario.Id)
            {
                return ErrorProhibido("La caja indicada no te pertenece.");
            }
        }
        else
        {
            caja = await Db.CajasTurnos
                .FirstOrDefaultAsync(c => c.EmpleadoId == usuario.Id && c.Estado);

            if (caja == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "Abre una caja antes de registrar el pago." });
            }
        }

        HashSet<int> metodosAgregados = new HashSet<int>();
        List<DetallePago> detalles = new List<DetallePago>();
        decimal total = 0;

        foreach (DetallePagoRequest item in request.Detalles)
        {
            if (item.Monto <= 0)
            {
                return BadRequest(new MensajeDto { Mensaje = "Cada monto debe ser mayor a cero." });
            }

            if (!metodosAgregados.Add(item.MetodoPagoId))
            {
                return BadRequest(new MensajeDto { Mensaje = "No repitas el mismo método de pago." });
            }

            MetodoPago metodo = await Db.MetodosPago.FindAsync(item.MetodoPagoId);

            if (metodo == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "Uno de los métodos de pago no existe." });
            }

            decimal monto = Math.Round(item.Monto, 2);

            detalles.Add(new DetallePago
            {
                MetodoPagoId = metodo.Id,
                MetodoPago = metodo,
                Monto = monto,
                Referencia = (item.Referencia ?? "").Trim()
            });

            total += monto;
        }

        total = Math.Round(total, 2);

        if (total != saldo)
        {
            return BadRequest(new MensajeDto { Mensaje = "El total del pago (" + total + ") debe ser igual al saldo pendiente (" + saldo + ")."
            });
        }

        EstadoPedido estadoPagado = await Db.EstadosPedido
            .FirstOrDefaultAsync(e => e.Nombre == "Pagado");

        if (estadoPagado == null)
        {
            return StatusCode(500, new MensajeDto { Mensaje = "Falta el estado Pagado en la base de datos." });
        }

        Pago pago = new Pago
        {
            PedidoId = pedido.Id,
            TurnoCajaId = caja.Id,
            FechaPago = Reloj.Ahora(),
            Estado = true,
            DetallePagos = detalles
        };

        try
        {
            pedido.IdEstado = estadoPagado.Id;
            pedido.Estado = estadoPagado;

            Db.Pagos.Add(pago);
            await Db.SaveChangesAsync();
            await transaccion.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "El pedido ya tiene un pago activo o fue actualizado por otra persona."
            });
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "40001" || ex.SqlState == "40P01")
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "El pedido fue actualizado por otra persona. Vuelve a intentarlo."
            });
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "El pedido fue actualizado por otra persona. Vuelve a intentarlo."
            });
        }

        Pago creado = await ConsultaPagos()
            .AsNoTracking()
            .FirstAsync(p => p.Id == pago.Id);

        return StatusCode(201, creado.ToDto());
    }

    [HttpPatch("{id}/anular")]
    public async Task<ActionResult<PagoDto>> Anular(int id)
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

        Pago pago = await ConsultaPagos().FirstOrDefaultAsync(p => p.Id == id);

        if (pago == null)
        {
            return NoEncontrado("No existe el pago.");
        }

        if (!pago.Estado)
        {
            return BadRequest(new MensajeDto { Mensaje = "El pago ya está anulado." });
        }

        EstadoPedido estadoPendiente = await Db.EstadosPedido
            .FirstOrDefaultAsync(e => e.Nombre == "Pendiente");

        if (estadoPendiente == null)
        {
            return StatusCode(500, new MensajeDto { Mensaje = "Falta el estado Pendiente en la base de datos." });
        }

        pago.Estado = false;

        if (pago.Factura != null)
        {
            pago.Factura.Estado = false;
        }

        if (pago.Pedido != null)
        {
            pago.Pedido.IdEstado = estadoPendiente.Id;
            pago.Pedido.Estado = estadoPendiente;
        }

        await Db.SaveChangesAsync();

        return Ok(pago.ToDto());
    }

    private IQueryable<Pago> ConsultaPagos()
    {
        return Db.Pagos
            .Include(p => p.DetallePagos)
                .ThenInclude(d => d.MetodoPago)
            .Include(p => p.Factura)
                .ThenInclude(f => f.DatoFiscal)
            .Include(p => p.Pedido)
                .ThenInclude(pe => pe.Estado)
            .Include(p => p.Pedido)
                .ThenInclude(pe => pe.Cliente)
                    .ThenInclude(c => c.Usuario)
            .AsSplitQuery();
    }
}
