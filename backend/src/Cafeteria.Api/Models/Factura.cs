namespace Cafeteria.Api.Models;

public class Factura
{
    public int Id { get; set; }
    public int PagoId { get; set; }
    public int DatoFiscalId { get; set; }
    public string NumeroFactura { get; set; } = "";
    public string CodigoAutorizacion { get; set; } = "";
    public DateTime FechaEmision { get; set; }
    public string Estado { get; set; } = "Emitida";
    public Pago Pago { get; set; }
    public DatoFiscal DatoFiscal { get; set; }
}
