using System.Text.Json.Serialization;

namespace Cafeteria.Api.Models;

public class PedidoItem
{
    public int IdPedido { get; set; }
    public Pedido Pedido { get; set; }
    public int IdProducto { get; set; }
    public Producto Producto { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}
