using Cafeteria.Api.Data;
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
        "Cancelado"
    };

    private static readonly Dictionary<string, string[]> CambiosPermitidos =
        new Dictionary<string, string[]>
        {
            { "Pendiente", new[] { "EnPreparacion", "Cancelado" } },
            { "EnPreparacion", new[] { "Listo", "Cancelado" } },
            { "Listo", new[] { "Entregado", "Cancelado" } },
            { "Entregado", new string[0] },
            { "Cancelado", new string[0] }
        };

    public PedidosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Listar(string estado)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!string.IsNullOrWhiteSpace(estado) && !EstadosValidos.Contains(estado))
        {
            return BadRequest(new { mensaje = "Ese estado no existe." });
        }

        IQueryable<Pedido> consulta = ConsultaPedidos();

        if (!EsAdmin(usuario))
        {
            consulta = consulta.Where(p => p.ClienteId == usuario.Id);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            consulta = consulta.Where(p => p.Estado.Nombre == estado);
        }

        List<Pedido> pedidos = await consulta
            .OrderByDescending(p => p.FechaCreacion)
            .ToListAsync();

        return Ok(pedidos.Select(Respuesta).ToList());
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Obtener(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        Pedido pedido = await ConsultaPedidos().FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
        {
            return NotFound(new { mensaje = "No existe el pedido." });
        }

        if (!EsAdmin(usuario) && pedido.ClienteId != usuario.Id)
        {
            return StatusCode(403, new { mensaje = "No puedes ver el pedido de otra persona." });
        }

        return Ok(Respuesta(pedido));
    }

    [HttpPost]
    public async Task<IActionResult> Crear(PedidoRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (request == null)
        {
            return BadRequest(new { mensaje = "Faltan los datos del pedido." });
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new { mensaje = "El pedido debe tener al menos un producto." });
        }

        string tipo = request.Tipo ?? "";

        if (tipo != "ParaLlevar" && tipo != "Mesa")
        {
            return BadRequest(new { mensaje = "El tipo debe ser ParaLlevar o Mesa." });
        }

        if (tipo == "Mesa" && (!request.NumeroMesa.HasValue || request.NumeroMesa.Value < 1))
        {
            return BadRequest(new { mensaje = "Escribe el número de mesa." });
        }

        string metodoPago = request.MetodoPago ?? "";

        if (metodoPago != "Efectivo" && metodoPago != "Tarjeta")
        {
            return BadRequest(new { mensaje = "El método de pago debe ser Efectivo o Tarjeta." });
        }

        string notas = (request.Notas ?? "").Trim();

        if (notas.Length > 300)
        {
            return BadRequest(new { mensaje = "Las observaciones son demasiado largas." });
        }

        EstadoPedido estadoPendiente = await Db.EstadosPedido
            .FirstOrDefaultAsync(e => e.Nombre == "Pendiente");

        if (estadoPendiente == null)
        {
            return StatusCode(500, new { mensaje = "Falta el estado Pendiente en la base de datos." });
        }

        using var transaccion = await Db.Database.BeginTransactionAsync();

        if (usuario.Cliente == null)
        {
            Db.Clientes.Add(new Cliente { UsuarioId = usuario.Id });
            await Db.SaveChangesAsync();
        }

        Pedido pedido = new Pedido
        {
            EstadoId = estadoPendiente.Id,
            Estado = estadoPendiente,
            NotasGenerales = notas,
            FechaCreacion = Reloj.Ahora(),
            ClienteId = usuario.Id,
            MeseroId = null,
            Total = 0,
            MetodoPago = metodoPago
        };

        if (tipo == "Mesa")
        {
            int numeroMesa = request.NumeroMesa.Value;
            Mesa mesa = await Db.Mesas.FirstOrDefaultAsync(m => m.NumeroMesa == numeroMesa);

            if (mesa == null)
            {
                mesa = new Mesa
                {
                    NumeroMesa = numeroMesa,
                    Capacidad = 4,
                    Estado = true
                };
                Db.Mesas.Add(mesa);
            }

            pedido.PedidoMesas.Add(new PedidoMesa { Mesa = mesa });
        }

        HashSet<int> productosAgregados = new HashSet<int>();
        List<(int ProductoId, string Nota)> notasItems = new List<(int, string)>();

        foreach (PedidoItemRequest item in request.Items)
        {
            if (item.Cantidad < 1 || item.Cantidad > 20)
            {
                return BadRequest(new { mensaje = "La cantidad debe estar entre 1 y 20." });
            }

            if (!productosAgregados.Add(item.ProductoId))
            {
                return BadRequest(new { mensaje = "No repitas el mismo producto en el pedido." });
            }

            Producto producto = await Db.Productos
                .FirstOrDefaultAsync(p => p.Id == item.ProductoId);

            if (producto == null)
            {
                return BadRequest(new { mensaje = "Uno de los productos no existe." });
            }

            if (!producto.Disponible)
            {
                return BadRequest(new
                {
                    mensaje = "El producto '" + producto.Nombre + "' no está disponible."
                });
            }

            string notasItem = (item.Notas ?? "").Trim();

            if (notasItem.Length > 150)
            {
                return BadRequest(new { mensaje = "Una nota de producto es demasiado larga." });
            }

            PedidoItem linea = new PedidoItem
            {
                ProductoId = producto.Id,
                Producto = producto,
                Cantidad = item.Cantidad,
                PrecioUnitario = producto.Precio
            };

            pedido.Items.Add(linea);
            pedido.Total = pedido.Total + (producto.Precio * item.Cantidad);

            if (notasItem.Length > 0)
            {
                notasItems.Add((producto.Id, notasItem));
            }
        }

        pedido.Total = Math.Round(pedido.Total, 2);

        Db.Pedidos.Add(pedido);
        await Db.SaveChangesAsync();

        if (notasItems.Count > 0)
        {
            foreach ((int productoId, string nota) in notasItems)
            {
                Db.PedidosItemsNotas.Add(new PedidoItemNota
                {
                    PedidoId = pedido.Id,
                    ProductoId = productoId,
                    Nota = nota
                });
            }

            await Db.SaveChangesAsync();
        }

        await transaccion.CommitAsync();

        Pedido creado = await ConsultaPedidos().FirstAsync(p => p.Id == pedido.Id);

        return StatusCode(201, Respuesta(creado));
    }

    [HttpPatch("{id}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, EstadoRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (request == null || string.IsNullOrWhiteSpace(request.Estado))
        {
            return BadRequest(new { mensaje = "Escribe el nuevo estado." });
        }

        string nuevoEstado = request.Estado.Trim();

        if (!EstadosValidos.Contains(nuevoEstado))
        {
            return BadRequest(new { mensaje = "Ese estado no existe." });
        }

        Pedido pedido = await ConsultaPedidos().FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
        {
            return NotFound(new { mensaje = "No existe el pedido." });
        }

        string estadoActual = pedido.Estado?.Nombre ?? "";

        if (!EsAdmin(usuario))
        {
            if (pedido.ClienteId != usuario.Id)
            {
                return StatusCode(403, new { mensaje = "No puedes cambiar el pedido de otra persona." });
            }

            if (estadoActual != "Pendiente" || nuevoEstado != "Cancelado")
            {
                return StatusCode(403, new
                {
                    mensaje = "Solo puedes cancelar tus pedidos que todavía están pendientes."
                });
            }
        }

        if (estadoActual == nuevoEstado)
        {
            return Ok(Respuesta(pedido));
        }

        if (!CambiosPermitidos.TryGetValue(estadoActual, out string[] permitidos))
        {
            return BadRequest(new { mensaje = "El pedido tiene un estado desconocido." });
        }

        if (!permitidos.Contains(nuevoEstado))
        {
            return BadRequest(new
            {
                mensaje = "No se puede pasar de " + estadoActual + " a " + nuevoEstado + "."
            });
        }

        EstadoPedido estadoNuevo = await Db.EstadosPedido
            .FirstOrDefaultAsync(e => e.Nombre == nuevoEstado);

        if (estadoNuevo == null)
        {
            return BadRequest(new { mensaje = "Ese estado no está configurado en la base de datos." });
        }

        pedido.EstadoId = estadoNuevo.Id;
        pedido.Estado = estadoNuevo;
        await Db.SaveChangesAsync();

        return Ok(Respuesta(pedido));
    }

    private IQueryable<Pedido> ConsultaPedidos()
    {
        return Db.Pedidos
            .Include(p => p.Estado)
            .Include(p => p.Cliente)
                .ThenInclude(c => c.Usuario)
            .Include(p => p.Items)
                .ThenInclude(i => i.Producto)
            .Include(p => p.Items)
                .ThenInclude(i => i.Notas)
            .Include(p => p.PedidoMesas)
                .ThenInclude(pm => pm.Mesa)
            .AsSplitQuery();
    }

    private static object Respuesta(Pedido pedido)
    {
        Mesa mesa = pedido.PedidoMesas.FirstOrDefault()?.Mesa;
        Usuario clienteUsuario = pedido.Cliente?.Usuario;

        var items = pedido.Items
            .OrderBy(i => i.ProductoId)
            .Select(i => new
            {
                id = i.ProductoId,
                pedidoId = i.PedidoId,
                productoId = i.ProductoId,
                producto = new
                {
                    i.Producto.Id,
                    i.Producto.Codigo,
                    i.Producto.Nombre,
                    i.Producto.Descripcion,
                    i.Producto.Precio,
                    i.Producto.ImgUrl,
                    i.Producto.Disponible,
                    i.Producto.CategoriaId
                },
                i.Cantidad,
                i.PrecioUnitario,
                notas = string.Join("; ", i.Notas.OrderBy(n => n.Id).Select(n => n.Nota))
            })
            .ToList();

        return new
        {
            pedido.Id,
            usuarioId = pedido.ClienteId ?? 0,
            usuario = clienteUsuario == null
                ? null
                : new
                {
                    clienteUsuario.Id,
                    clienteUsuario.Nombre,
                    clienteUsuario.Email,
                    rol = "cliente"
                },
            tipo = mesa == null ? "ParaLlevar" : "Mesa",
            numeroMesa = mesa?.NumeroMesa,
            pedido.MetodoPago,
            estado = pedido.Estado?.Nombre ?? "",
            pedido.Total,
            notas = pedido.NotasGenerales,
            creadoEn = pedido.FechaCreacion,
            items
        };
    }
}

public class PedidoRequest
{
    public string Tipo { get; set; } = "ParaLlevar";
    public int? NumeroMesa { get; set; }
    public string MetodoPago { get; set; } = "Efectivo";
    public string Notas { get; set; } = "";
    public List<PedidoItemRequest> Items { get; set; } = new List<PedidoItemRequest>();
}

public class PedidoItemRequest
{
    public int ProductoId { get; set; }
    public int Cantidad { get; set; }
    public string Notas { get; set; } = "";
}

public class EstadoRequest
{
    public string Estado { get; set; }
}
