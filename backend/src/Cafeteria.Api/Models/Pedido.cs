namespace Cafeteria.Api.Models;

public class Pedido
{
    public int Id { get; set; }
    public int EstadoId { get; set; }
    public EstadoPedido Estado { get; set; }
    public string NotasGenerales { get; set; } = "";
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public int? MeseroId { get; set; }
    public Empleado Mesero { get; set; }
    public int? ClienteId { get; set; }
    public Cliente Cliente { get; set; }
    public decimal Total { get; set; }
    public string MetodoPago { get; set; } = "Efectivo";
    public ICollection<PedidoItem> Items { get; set; } = new List<PedidoItem>();
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
    public ICollection<PedidoMesa> PedidoMesas { get; set; } = new List<PedidoMesa>();
}
