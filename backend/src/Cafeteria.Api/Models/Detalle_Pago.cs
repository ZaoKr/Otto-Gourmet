namespace Cafeteria.Api.Models;

public class DetallePago
{
    public int Id { get; set; }
    public int PagoId { get; set; }
    public Pago Pago { get; set; }
    public int MetodoPagoId { get; set; }
    public MetodoPago MetodoPago { get; set; }
    public decimal Monto { get; set; }
    public string Referencia { get; set; }
}
