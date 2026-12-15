namespace Cafeteria.Api.Models;

public class PedidoItem
{
    public int PedidoId { get; set; }
    public int ProductoId { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public Pedido Pedido { get; set; }
    public Producto Producto { get; set; }
    public ICollection<PedidoItemNota> Notas { get; set; } = new List<PedidoItemNota>();
}
