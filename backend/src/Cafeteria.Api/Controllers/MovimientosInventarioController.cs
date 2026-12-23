using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/inventario/movimientos")]
public class MovimientosInventarioController : ControladorBase
{
    public MovimientosInventarioController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<MovimientoInventarioDto>>> Listar(
        int? insumoId,
        string tipo,
        DateTime? desde,
        DateTime? hasta)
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

        IQueryable<MovimientoInventario> consulta = Db.MovimientosInventario
            .Include(m => m.Insumo)
                .ThenInclude(i => i.MovimientosInventario)
            .Include(m => m.Usuario);

        if (insumoId.HasValue)
        {
            consulta = consulta.Where(m => m.InsumoId == insumoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            string tipoNormalizado = NormalizarTipo(tipo);

            if (tipoNormalizado == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "El tipo debe ser Entrada, Salida o Ajuste." });
            }

            consulta = consulta.Where(m => m.TipoMovimiento == tipoNormalizado);
        }

        if (desde.HasValue)
        {
            consulta = consulta.Where(m => m.Fecha >= desde.Value);
        }

        if (hasta.HasValue)
        {
            consulta = consulta.Where(m => m.Fecha <= hasta.Value);
        }

        List<MovimientoInventario> movimientos = await consulta
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.Id)
            .ToListAsync();

        return Ok(movimientos
            .Select(m => m.ToDto(m.Insumo.CalcularStock()))
            .ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MovimientoInventarioDto>> Obtener(int id)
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

        MovimientoInventario movimiento = await Db.MovimientosInventario
            .Include(m => m.Insumo)
                .ThenInclude(i => i.MovimientosInventario)
            .Include(m => m.Usuario)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movimiento == null)
        {
            return NoEncontrado("No existe el movimiento de inventario.");
        }

        return Ok(movimiento.ToDto(movimiento.Insumo.CalcularStock()));
    }

    [HttpPost]
    public async Task<ActionResult<MovimientoInventarioDto>> Crear(MovimientoInventarioRequest request)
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
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos del movimiento." });
        }

        string tipo = NormalizarTipo(request.TipoMovimiento);

        if (tipo == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "El tipo debe ser Entrada, Salida o Ajuste." });
        }

        decimal cantidad = Math.Round(request.Cantidad, 3);

        if (tipo == "Entrada" && cantidad <= 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "La cantidad de entrada debe ser mayor a cero." });
        }

        if (tipo == "Salida" && cantidad <= 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "La cantidad de salida debe ser mayor a cero." });
        }

        if (tipo == "Ajuste" && cantidad == 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El ajuste no puede ser cero." });
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        Insumo insumo = await Db.Insumos
            .Include(i => i.UnidadMedida)
            .Include(i => i.MovimientosInventario)
            .FirstOrDefaultAsync(i => i.Id == request.InsumoId);

        if (insumo == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "El insumo no existe." });
        }

        if (!insumo.Estado)
        {
            return BadRequest(new MensajeDto { Mensaje = "El insumo está inactivo." });
        }

        decimal stockActual = insumo.CalcularStock();

        if (tipo == "Salida" && cantidad > stockActual)
        {
            return BadRequest(new MensajeDto { Mensaje = "No hay stock suficiente. Stock actual: " + stockActual + "."
            });
        }

        if (tipo == "Ajuste" && stockActual + cantidad < 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El ajuste dejaría el stock en negativo. Stock actual: " + stockActual + "."
            });
        }

        string motivo = (request.Motivo ?? "").Trim();

        if (motivo.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El motivo es demasiado largo." });
        }

        MovimientoInventario movimiento = new MovimientoInventario
        {
            InsumoId = insumo.Id,
            UsuarioId = usuario.Id,
            TipoMovimiento = tipo,
            Cantidad = cantidad,
            Fecha = Reloj.Ahora(),
            Descripcion = motivo
        };

        Db.MovimientosInventario.Add(movimiento);

        decimal nuevoStock = tipo == "Salida"
            ? stockActual - cantidad
            : stockActual + cantidad;

        insumo.Stock = Math.Round(nuevoStock, 3);

        try
        {
            await Db.SaveChangesAsync();
            await transaccion.CommitAsync();
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "El stock fue actualizado por otra persona. Vuelve a intentarlo."
            });
        }

        MovimientoInventario creado = await Db.MovimientosInventario
            .Include(m => m.Insumo)
                .ThenInclude(i => i.MovimientosInventario)
            .Include(m => m.Usuario)
            .FirstAsync(m => m.Id == movimiento.Id);

        return StatusCode(201, creado.ToDto(creado.Insumo.CalcularStock()));
    }

    private static string NormalizarTipo(string tipo)
    {
        if (string.IsNullOrWhiteSpace(tipo))
        {
            return null;
        }

        string normalizado = tipo.Trim().ToLowerInvariant();

        if (normalizado == "entrada")
        {
            return "Entrada";
        }

        if (normalizado == "salida")
        {
            return "Salida";
        }

        if (normalizado == "ajuste")
        {
            return "Ajuste";
        }

        return null;
    }
}
