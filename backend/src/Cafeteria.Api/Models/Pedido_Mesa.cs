using System.ComponentModel.DataAnnotations.Schema;

namespace Cafeteria.Api.Models;

public class PedidoMesa
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    [ForeignKey("PedidoId")]
    public Pedido Pedido { get; set; }
    public int MesaId { get; set; }
    [ForeignKey("MesaId")]
    public Mesa Mesa { get; set; }
}
