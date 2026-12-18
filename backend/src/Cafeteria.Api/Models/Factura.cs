namespace Cafeteria.Api.Models;

public class Factura
{
    public int Id { get; set; }
    public int PagoId { get; set; }
    public Pago Pago { get; set; }
    public int DatoFiscalId { get; set; }
    public DatoFiscal DatoFiscal { get; set; }
    public string NumeroFactura { get; set; } = "";
    public string CodigoControl { get; set; } = "";
    public DateTime FechaEmision { get; set; }
    public bool Estado { get; set; }
}
