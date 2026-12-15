namespace Cafeteria.Api.Models;

public class PedidoMesa
{
    public int PedidoId { get; set; }
    public int MesaId { get; set; }
    public Pedido Pedido { get; set; }
    public Mesa Mesa { get; set; }
}
