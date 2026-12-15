namespace Cafeteria.Api.Models;

public class Pago
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public Pedido Pedido { get; set; }
    public int TurnoCajaId { get; set; }
    public CajaTurno TurnoCaja { get; set; }
    public DateTime FechaPago { get; set; }
    public bool Estado { get; set; } = true;
    public ICollection<DetallePago> DetallePagos { get; set; } = new List<DetallePago>();
    public Factura Factura { get; set; }
}
