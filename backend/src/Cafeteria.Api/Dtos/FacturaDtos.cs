namespace Cafeteria.Api.Dtos;

public class FacturaDto
{
    public int Id { get; set; }
    public int PagoId { get; set; }
    public int DatoFiscalId { get; set; }
    public DatoFiscalDto DatoFiscal { get; set; }
    public string NumeroFactura { get; set; } = "";
    public string CodigoAutorizacion { get; set; } = "";
    public DateTime FechaEmision { get; set; }
    public string Estado { get; set; } = "";
}

public class FacturaRequest
{
    public int PagoId { get; set; }
    public int? DatoFiscalId { get; set; }
    public DatoFiscalRequest DatoFiscal { get; set; }
}
