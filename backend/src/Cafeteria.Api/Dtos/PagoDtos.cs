using System.ComponentModel.DataAnnotations;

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
    [Range(1, int.MaxValue, ErrorMessage = "Falta indicar el pedido.")]
    public int PedidoId { get; set; }

    public int? TurnoCajaId { get; set; }

    [Required(ErrorMessage = "El pago debe tener al menos un detalle.")]
    [MinLength(1, ErrorMessage = "El pago debe tener al menos un detalle.")]
    public List<DetallePagoRequest> Detalles { get; set; } = new();
}

public class DetallePagoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Uno de los métodos de pago no existe.")]
    public int MetodoPagoId { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Cada monto debe ser mayor a cero.")]
    public decimal Monto { get; set; }

    [StringLength(255, ErrorMessage = "La referencia es demasiado larga.")]
    public string Referencia { get; set; } = "";
}
