namespace Cafeteria.Api.Models;
public class PedidoMesa
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public Pedido Pedido { get; set; }
    public int MesaId { get; set; }
    public Mesa Mesa { get; set; }
}