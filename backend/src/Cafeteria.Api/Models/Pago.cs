namespace Cafeteria.Api.Models;
public class Pago
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public Pedido Pedido { get; set; }
    public int TurnoCajaId  { get; set; }
    public DateTime FechaPago { get; set; }
    public bool Estado { get; set; }
    public ICollection<DetallePago> DetallePagos { get; set; }
    public Factura Factura { get; set; }
}