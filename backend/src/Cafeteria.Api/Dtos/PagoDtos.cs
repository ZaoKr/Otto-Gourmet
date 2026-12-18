namespace Cafeteria.Api.Dtos;

public class PagoDto
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public int TurnoCajaId { get; set; }
    public DateTime FechaPago { get; set; }
    public bool Estado { get; set; }
    public decimal Total { get; set; }
    public List<DetallePagoDto> Detalles { get; set; } = new();
    public FacturaDto Factura { get; set; }
}

public class DetallePagoDto
{
    public int PagoId { get; set; }
    public int MetodoPagoId { get; set; }
    public string MetodoPago { get; set; } = "";
    public decimal Monto { get; set; }
    public string Referencia { get; set; } = "";
}

public class PagoRequest
{
    public int PedidoId { get; set; }
    public int? TurnoCajaId { get; set; }
    public List<DetallePagoRequest> Detalles { get; set; } = new();
}

public class DetallePagoRequest
{
    public int MetodoPagoId { get; set; }
    public decimal Monto { get; set; }
    public string Referencia { get; set; } = "";
}
