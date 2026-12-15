using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Cafeteria.Api.Models;

public class PedidoItem
{
    [Key]
    public int Id { get; set; }
    public int IdPedido { get; set; }
    [ForeignKey("IdPedido")]
    public Pedido Pedido { get; set; } = null!;
    public int IdProducto { get; set; }
    [ForeignKey("IdProducto")]
    public Producto Producto { get; set; } = null!;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public ICollection<PedidoItemNota> Notas { get; set; } = new List<PedidoItemNota>();
}
