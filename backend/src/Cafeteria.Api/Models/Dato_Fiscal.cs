namespace Cafeteria.Api.Models;

public class DatoFiscal
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string RazonSocial { get; set; } = "";
    public string NumeroDocumento { get; set; } = "";
    public string TipoDocumento { get; set; } = "";
    public Cliente Cliente { get; set; }
    public ICollection<Factura> Facturas { get; set; } = new List<Factura>();
}
