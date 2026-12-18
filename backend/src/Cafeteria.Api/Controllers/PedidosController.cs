using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/pedidos")]
public class PedidosController : ControladorBase
{
    private static readonly string[] EstadosValidos =
    {
        "Pendiente",
        "EnPreparacion",
        "Listo",
        "Entregado",
        "Pagado",
        "Cancelado"
    };

    private static readonly Dictionary<string, string[]> CambiosPermitidos =
        new Dictionary<string, string[]>
        {
            { "Pendiente", new[] { "EnPreparacion", "Cancelado" } },
            { "EnPreparacion", new[] { "Listo", "Cancelado" } },
            { "Listo", new[] { "Entregado", "Cancelado" } },
            { "Entregado", new string[0] },
            { "Pagado", new string[0] },
            { "Cancelado", new string[0] }
        };

    private static readonly string[] EstadosQueLiberanMesa =
    {
        "Cancelado",
        "Entregado",
        "Pagado"
    };

    public PedidosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<PedidoDto>>> Listar(string estado)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        EstadoPedido estadoFiltro = null;

        if (!string.IsNullOrWhiteSpace(estado))
        {
            string estadoBuscado = estado.Trim().ToLower();
            estadoFiltro = await Db.EstadosPedido
                .FirstOrDefaultAsync(e => e.Nombre.ToLower() == estadoBuscado);

            if (estadoFiltro == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "Ese estado no existe." });
            }
        }

        IQueryable<Pedido> consulta = ConsultaPedidos();

        if (!EsPersonal(usuario))
        {
            consulta = consulta.Where(p => p.IdCliente == usuario.Id);
        }

        if (estadoFiltro != null)
        {
            consulta = consulta.Where(p => p.IdEstado == estadoFiltro.Id);
        }

        List<Pedido> pedidos = await consulta
            .OrderByDescending(p => p.FechaCreacion)
            .ThenByDescending(p => p.Id)
            .ToListAsync();

        return Ok(pedidos.Select(p => p.ToDto()).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<PedidoDto>> Obtener(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        Pedido pedido = await ConsultaPedidos().FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
        {
            return NoEncontrado("No existe el pedido.");
        }

        if (!EsPersonal(usuario) && pedido.IdCliente != usuario.Id)
        {
            return ErrorProhibido("No puedes ver el pedido de otra persona.");
        }

        return Ok(pedido.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<PedidoDto>> Crear(PedidoRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos del pedido." });
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El pedido debe tener al menos un producto." });
        }

        string tipo = (request.Tipo ?? "").Trim();

        if (tipo != "ParaLlevar" && tipo != "Mesa")
        {
            return BadRequest(new MensajeDto { Mensaje = "El tipo debe ser ParaLlevar o Mesa." });
        }

        List<int> numerosMesa = new List<int>();

        if (request.NumerosMesa != null)
        {
            numerosMesa.AddRange(request.NumerosMesa);
        }

        if (request.NumeroMesa.HasValue)
        {
            numerosMesa.Add(request.NumeroMesa.Value);
        }

        numerosMesa = numerosMesa.Distinct().ToList();

        if (tipo == "Mesa")
        {
            if (numerosMesa.Count == 0)
            {
                return BadRequest(new MensajeDto { Mensaje = "Escribe el número de mesa." });
            }

            if (numerosMesa.Any(n => n < 1))
            {
                return BadRequest(new MensajeDto { Mensaje = "Escribe un número de mesa válido." });
            }
        }

        string metodoPago = (request.MetodoPago ?? "").Trim();

        if (metodoPago.Length == 0)
        {
            metodoPago = "Efectivo";
        }

        MetodoPago metodo = await Db.MetodosPago
            .FirstOrDefaultAsync(m => m.Nombre.ToLower() == metodoPago.ToLower());

        if (metodo == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Ese método de pago no existe." });
        }

        metodoPago = metodo.Nombre;

        string notas = (request.Notas ?? "").Trim();

        if (notas.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "Las observaciones son demasiado largas." });
        }

        EstadoPedido estadoPendiente = await Db.EstadosPedido
            .FirstOrDefaultAsync(e => e.Nombre == "Pendiente");

        if (estadoPendiente == null)
        {
            return StatusCode(500, new MensajeDto { Mensaje = "Falta el estado Pendiente en la base de datos." });
        }

        int? clienteId = null;
        int? meseroId = null;

        if (usuario.Cliente != null)
        {
            clienteId = usuario.Id;
        }
        else if (usuario.Empleado != null && usuario.Empleado.Estado)
        {
            meseroId = usuario.Id;
        }
        else
        {
            return ErrorProhibido("Tu usuario no tiene perfil de cliente ni de empleado.");
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        int pedidoId;

        try
        {
            List<Mesa> mesas = new List<Mesa>();

            if (tipo == "Mesa")
            {
                foreach (int numeroMesa in numerosMesa)
                {
                    Mesa mesa = await Db.Mesas.FirstOrDefaultAsync(m => m.Numero == numeroMesa);

                    if (mesa == null)
                    {
                        return BadRequest(new MensajeDto { Mensaje = "La mesa " + numeroMesa + " no existe." });
                    }

                    if (!mesa.Estado)
                    {
                        return BadRequest(new MensajeDto { Mensaje = "La mesa " + numeroMesa + " no está disponible." });
                    }

                    if (await MesaOcupada(mesa.Id))
                    {
                        return Conflict(new MensajeDto { Mensaje = "La mesa " + numeroMesa + " está ocupada por otro pedido." });
                    }

                    mesas.Add(mesa);
                }
            }

            Pedido pedido = new Pedido
            {
                IdEstado = estadoPendiente.Id,
                Estado = estadoPendiente,
                NotasGenerales = notas,
                FechaCreacion = Reloj.Ahora(),
                IdCliente = clienteId,
                IdMesero = meseroId,
                Total = 0,
                MetodoPago = metodoPago
            };

            foreach (Mesa mesa in mesas)
            {
                pedido.PedidoMesas.Add(new PedidoMesa { Mesa = mesa });
            }

            HashSet<int> productosAgregados = new HashSet<int>();
            Dictionary<int, (Insumo Insumo, decimal Cantidad)> consumos =
                new Dictionary<int, (Insumo Insumo, decimal Cantidad)>();
            decimal total = 0;

            foreach (PedidoItemRequest item in request.Items)
            {
                if (item.Cantidad < 1 || item.Cantidad > 20)
                {
                    return BadRequest(new MensajeDto { Mensaje = "La cantidad debe estar entre 1 y 20." });
                }

                if (!productosAgregados.Add(item.ProductoId))
                {
                    return BadRequest(new MensajeDto { Mensaje = "No repitas el mismo producto en el pedido." });
                }

                Producto producto = await Db.Productos
                    .AsNoTracking()
                    .Include(p => p.RecetaIngredientes)
                        .ThenInclude(r => r.Insumo)
                            .ThenInclude(i => i.UnidadMedida)
                    .Include(p => p.RecetaIngredientes)
                        .ThenInclude(r => r.Insumo)
                            .ThenInclude(i => i.MovimientosInventario)
                    .FirstOrDefaultAsync(p => p.Id == item.ProductoId);

                if (producto == null)
                {
                    return BadRequest(new MensajeDto { Mensaje = "Uno de los productos no existe." });
                }

                if (!producto.Disponible)
                {
                    return BadRequest(new MensajeDto { Mensaje = "El producto '" + producto.Nombre + "' no está disponible."
                    });
                }

                string notasItem = (item.Notas ?? "").Trim();

                if (notasItem.Length > 150)
                {
                    return BadRequest(new MensajeDto { Mensaje = "Una nota de producto es demasiado larga." });
                }

                PedidoItem linea = new PedidoItem
                {
                    IdProducto = producto.Id,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = producto.Precio
                };

                if (notasItem.Length > 0)
                {
                    linea.Notas.Add(new PedidoItemNota { Nota = notasItem });
                }

                pedido.Items.Add(linea);
                total += producto.Precio * item.Cantidad;

                foreach (Receta_Ingrediente ingrediente in producto.RecetaIngredientes)
                {
                    decimal requerido = Math.Round(ingrediente.Cantidad * item.Cantidad, 3);

                    if (requerido <= 0)
                    {
                        continue;
                    }

                    if (consumos.TryGetValue(ingrediente.InsumoId, out var actual))
                    {
                        consumos[ingrediente.InsumoId] = (actual.Insumo, actual.Cantidad + requerido);
                    }
                    else
                    {
                        consumos[ingrediente.InsumoId] = (ingrediente.Insumo, requerido);
                    }
                }
            }

            foreach ((Insumo insumo, decimal cantidad) in consumos.Values)
            {
                decimal stockActual = Math.Round(insumo.CalcularStock(), 3);

                if (cantidad > stockActual)
                {
                    return BadRequest(new MensajeDto
                    {
                        Mensaje = "No hay stock suficiente de " + insumo.Nombre + ". Disponible: " + stockActual +
                            ", requerido: " + cantidad + "."
                    });
                }
            }

            foreach (KeyValuePair<int, (Insumo Insumo, decimal Cantidad)> consumo in consumos)
            {
                Insumo insumo = consumo.Value.Insumo;
                decimal cantidad = consumo.Value.Cantidad;

                int filas = await Db.Insumos
                    .Where(i => i.Id == insumo.Id && i.Stock >= cantidad)
                    .ExecuteUpdateAsync(s => s.SetProperty(i => i.Stock, i => i.Stock - cantidad));

                if (filas == 0)
                {
                    await transaccion.RollbackAsync();

                    return BadRequest(new MensajeDto
                    {
                        Mensaje = "No hay stock suficiente de " + insumo.Nombre + "."
                    });
                }
            }

            pedido.Total = Math.Round(total, 2);

            Db.Pedidos.Add(pedido);
            await Db.SaveChangesAsync();
            pedidoId = pedido.Id;

            if (consumos.Count > 0)
            {
                foreach (KeyValuePair<int, (Insumo Insumo, decimal Cantidad)> consumo in consumos)
                {
                    Db.MovimientosInventario.Add(new MovimientoInventario
                    {
                        InsumoId = consumo.Key,
                        UsuarioId = usuario.Id,
                        TipoMovimiento = "Salida",
                        Cantidad = consumo.Value.Cantidad,
                        Fecha = pedido.FechaCreacion,
                        Descripcion = "Consumo por pedido #" + pedido.Id
                    });
                }

                await Db.SaveChangesAsync();
            }

            await transaccion.CommitAsync();
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "La mesa o el stock fueron actualizados por otra persona. Vuelve a intentarlo."
            });
        }

        Pedido creado = await ConsultaPedidos()
            .AsNoTracking()
            .FirstAsync(p => p.Id == pedidoId);

        return StatusCode(201, creado.ToDto());
    }

    [HttpPatch("{id}/estado")]
    public async Task<ActionResult<PedidoDto>> CambiarEstado(int id, EstadoRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (request == null || string.IsNullOrWhiteSpace(request.Estado))
        {
            return BadRequest(new MensajeDto { Mensaje = "Escribe el nuevo estado." });
        }

        string nuevoEstado = request.Estado.Trim();

        if (!EstadosValidos.Contains(nuevoEstado))
        {
            return BadRequest(new MensajeDto { Mensaje = "Ese estado no existe." });
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            Pedido pedido = await ConsultaPedidos().FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NoEncontrado("No existe el pedido.");
            }

            string estadoActual = pedido.Estado?.Nombre ?? "";

            if (!EsPersonal(usuario))
            {
                if (pedido.IdCliente != usuario.Id)
                {
                    return ErrorProhibido("No puedes cambiar el pedido de otra persona.");
                }

                if (estadoActual != "Pendiente" || nuevoEstado != "Cancelado")
                {
                    return ErrorProhibido("Solo puedes cancelar tus pedidos que todavía están pendientes.");
                }
            }

            if (estadoActual == nuevoEstado)
            {
                return Ok(pedido.ToDto());
            }

            if (!CambiosPermitidos.TryGetValue(estadoActual, out string[] permitidos))
            {
                return BadRequest(new MensajeDto { Mensaje = "El pedido tiene un estado desconocido." });
            }

            if (!permitidos.Contains(nuevoEstado))
            {
                return BadRequest(new MensajeDto { Mensaje = "No se puede pasar de " + estadoActual + " a " + nuevoEstado + "."
                });
            }

            EstadoPedido estadoNuevo = await Db.EstadosPedido
                .FirstOrDefaultAsync(e => e.Nombre == nuevoEstado);

            if (estadoNuevo == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "Ese estado no está configurado en la base de datos." });
            }

            if (nuevoEstado == "Cancelado")
            {
                string descripcionConsumo = "Consumo por pedido #" + pedido.Id;
                List<MovimientoInventario> consumos = await Db.MovimientosInventario
                    .Where(m => m.TipoMovimiento == "Salida" && m.Descripcion == descripcionConsumo)
                    .ToListAsync();

                foreach (IGrouping<int, MovimientoInventario> grupo in consumos.GroupBy(m => m.InsumoId))
                {
                    decimal cantidad = Math.Round(grupo.Sum(m => m.Cantidad), 3);

                    if (cantidad <= 0)
                    {
                        continue;
                    }

                    await Db.Insumos
                        .Where(i => i.Id == grupo.Key)
                        .ExecuteUpdateAsync(s => s.SetProperty(i => i.Stock, i => i.Stock + cantidad));

                    Db.MovimientosInventario.Add(new MovimientoInventario
                    {
                        InsumoId = grupo.Key,
                        UsuarioId = usuario.Id,
                        TipoMovimiento = "Entrada",
                        Cantidad = cantidad,
                        Fecha = Reloj.Ahora(),
                        Descripcion = "Cancelación pedido #" + pedido.Id
                    });
                }
            }

            pedido.IdEstado = estadoNuevo.Id;
            pedido.Estado = estadoNuevo;
            await Db.SaveChangesAsync();
            await transaccion.CommitAsync();

            return Ok(pedido.ToDto());
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "El pedido fue actualizado por otra persona. Vuelve a intentarlo."
            });
        }
    }

    [HttpPatch("{id}/mesa")]
    public async Task<ActionResult<PedidoDto>> AsignarMesa(int id, AsignarMesaRequest request)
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
            return BadRequest(new MensajeDto { Mensaje = "Falta indicar la mesa." });
        }

        List<int> numerosMesa = new List<int>();

        if (request.NumerosMesa != null)
        {
            numerosMesa.AddRange(request.NumerosMesa);
        }

        if (request.NumeroMesa.HasValue)
        {
            numerosMesa.Add(request.NumeroMesa.Value);
        }

        numerosMesa = numerosMesa.Distinct().ToList();

        if (numerosMesa.Any(n => n < 1))
        {
            return BadRequest(new MensajeDto { Mensaje = "La mesa no existe." });
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        int pedidoId;

        try
        {
            Pedido pedido = await ConsultaPedidos().FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NoEncontrado("No existe el pedido.");
            }

            string estadoActual = pedido.Estado?.Nombre ?? "";

            if (estadoActual == "Cancelado" || estadoActual == "Entregado" || estadoActual == "Pagado")
            {
                return BadRequest(new MensajeDto { Mensaje = "No se puede cambiar la mesa de un pedido " + estadoActual.ToLower() + "." });
            }

            List<Mesa> mesas = new List<Mesa>();

            foreach (int numeroMesa in numerosMesa)
            {
                Mesa mesa = await Db.Mesas.FirstOrDefaultAsync(m => m.Numero == numeroMesa);

                if (mesa == null)
                {
                    return BadRequest(new MensajeDto { Mensaje = "La mesa " + numeroMesa + " no existe." });
                }

                if (!mesa.Estado)
                {
                    return BadRequest(new MensajeDto { Mensaje = "La mesa " + numeroMesa + " no está disponible." });
                }

                if (await MesaOcupada(mesa.Id, pedido.Id))
                {
                    return Conflict(new MensajeDto { Mensaje = "La mesa " + numeroMesa + " está ocupada por otro pedido." });
                }

                mesas.Add(mesa);
            }

            Db.PedidosMesas.RemoveRange(pedido.PedidoMesas);
            await Db.SaveChangesAsync();

            foreach (Mesa mesa in mesas)
            {
                Db.PedidosMesas.Add(new PedidoMesa
                {
                    PedidoId = pedido.Id,
                    MesaId = mesa.Id
                });
            }

            if (mesas.Count > 0)
            {
                await Db.SaveChangesAsync();
            }

            pedidoId = pedido.Id;
            await transaccion.CommitAsync();
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "La mesa fue ocupada por otro pedido. Vuelve a intentarlo."
            });
        }

        Pedido actualizado = await ConsultaPedidos()
            .AsNoTracking()
            .FirstAsync(p => p.Id == pedidoId);

        return Ok(actualizado.ToDto());
    }

    [HttpGet("estados")]
    public async Task<ActionResult<List<EstadoPedidoDto>>> Estados()
    {
        List<EstadoPedidoDto> estados = await Db.EstadosPedido
            .AsNoTracking()
            .OrderBy(e => e.Id)
            .Select(e => new EstadoPedidoDto
            {
                Id = e.Id,
                Nombre = e.Nombre,
                Descripcion = e.Descripcion ?? ""
            })
            .ToListAsync();

        return Ok(estados);
    }

    private async Task<bool> MesaOcupada(int mesaId, int? excluirPedidoId = null)
    {
        IQueryable<PedidoMesa> consulta = Db.PedidosMesas
            .Where(pm =>
                pm.MesaId == mesaId &&
                !EstadosQueLiberanMesa.Contains(pm.Pedido.Estado.Nombre));

        if (excluirPedidoId.HasValue)
        {
            consulta = consulta.Where(pm => pm.PedidoId != excluirPedidoId.Value);
        }

        return await consulta.AnyAsync();
    }

    private IQueryable<Pedido> ConsultaPedidos()
    {
        return Db.Pedidos
            .Include(p => p.Estado)
            .Include(p => p.Cliente)
                .ThenInclude(c => c.Usuario)
            .Include(p => p.Mesero)
                .ThenInclude(m => m.User)
            .Include(p => p.Mesero)
                .ThenInclude(m => m.EmpleadoRoles)
                    .ThenInclude(er => er.Rol)
            .Include(p => p.Items)
                .ThenInclude(i => i.Producto)
                    .ThenInclude(pr => pr.Categoria)
            .Include(p => p.Items)
                .ThenInclude(i => i.Notas)
            .Include(p => p.PedidoMesas)
                .ThenInclude(pm => pm.Mesa)
            .Include(p => p.Pagos)
                .ThenInclude(pg => pg.DetallePagos)
                    .ThenInclude(d => d.MetodoPago)
            .AsSplitQuery();
    }
}
