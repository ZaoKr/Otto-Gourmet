using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/admin")]
public class AdminController : ControladorBase
{
    public AdminController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet("resumen")]
    public async Task<ActionResult<AdminResumenDto>> Resumen()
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

        DateTime hoy = Reloj.Hoy();
        DateTime manana = hoy.AddDays(1);

        List<Pedido> pedidosHoy = await Db.Pedidos
            .AsNoTracking()
            .Include(p => p.Estado)
            .Where(p => p.FechaCreacion >= hoy && p.FechaCreacion < manana)
            .ToListAsync();

        List<int> idsPedidosValidos = pedidosHoy
            .Where(p => p.Estado == null || p.Estado.Nombre != "Cancelado")
            .Select(p => p.Id)
            .ToList();

        List<PedidoItem> itemsHoy = await Db.PedidoItems
            .AsNoTracking()
            .Include(i => i.Producto)
            .Where(i => idsPedidosValidos.Contains(i.IdPedido))
            .ToListAsync();

        List<TopProductoDto> topProductos = itemsHoy
            .GroupBy(i => i.Producto.Nombre)
            .Select(g => new TopProductoDto
            {
                Nombre = g.Key,
                Cantidad = g.Sum(i => i.Cantidad)
            })
            .OrderByDescending(x => x.Cantidad)
            .Take(5)
            .ToList();

        int pendientes = await Db.Pedidos.CountAsync(p => p.Estado.Nombre == "Pendiente");
        int enPreparacion = await Db.Pedidos.CountAsync(p => p.Estado.Nombre == "EnPreparacion");
        int listos = await Db.Pedidos.CountAsync(p => p.Estado.Nombre == "Listo");
        int clientes = await Db.Clientes.CountAsync();
        int productos = await Db.Productos.CountAsync();

        List<Pago> pagosHoy = await Db.Pagos
            .AsNoTracking()
            .Include(p => p.DetallePagos)
            .Where(p => p.Estado && p.FechaPago >= hoy && p.FechaPago < manana)
            .ToListAsync();

        decimal ventasHoy = pagosHoy
            .SelectMany(p => p.DetallePagos)
            .Sum(d => d.Monto);

        AdminResumenDto resumen = new AdminResumenDto
        {
            PedidosHoy = idsPedidosValidos.Count,
            VentasHoy = Math.Round(ventasHoy, 2),
            Pendientes = pendientes,
            EnPreparacion = enPreparacion,
            Listos = listos,
            Clientes = clientes,
            Productos = productos,
            TopProductos = topProductos
        };

        return Ok(resumen);
    }
}
