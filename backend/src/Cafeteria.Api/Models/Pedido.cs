using System.ComponentModel.DataAnnotations;
using Cafeteria.Api.Data;

namespace Cafeteria.Api.Models;

public class Pedido
{
    public int Id { get; set; }
    public int IdEstado { get; set; }
    public EstadoPedido Estado { get; set; }
    public string NotasGenerales { get; set; } = "";
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public int IdMesero { get; set; }
    public Empleado Mesero { get; set; }
    public int IdCliente { get; set; }
    public Cliente Cliente { get; set; }
    public ICollection<PedidoItem> Items { get; set; } = new List<PedidoItem>();
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
    public ICollection<PedidoMesa> PedidoMesas { get; set; } = new List<PedidoMesa>();
}
