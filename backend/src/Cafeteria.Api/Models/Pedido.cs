using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Cafeteria.Api.Models;

public class Pedido
{
    [Key]
    public int Id { get; set; }
    public int IdEstado { get; set; }
    [ForeignKey("IdEstado")]
    public EstadoPedido Estado { get; set; }
    public string NotasGenerales { get; set; } = "";
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public int? IdMesero { get; set; }
    [ForeignKey("IdMesero")]
    public Empleado Mesero { get; set; }
    public int? IdCliente { get; set; }
    [ForeignKey("IdCliente")]
    public Cliente Cliente { get; set; }
    public decimal Total { get; set; }
    public string MetodoPago { get; set; } = "Efectivo";
    public ICollection<PedidoItem> Items { get; set; } = new List<PedidoItem>();
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
    public ICollection<PedidoMesa> PedidoMesas { get; set; } = new List<PedidoMesa>();
}
