using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Dtos;

public class InsumoDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal Stock { get; set; }
    public decimal StockMinimo { get; set; }
    public int UnidadMedidaId { get; set; }
    public string UnidadMedida { get; set; } = "";
    public string Abreviatura { get; set; } = "";
    public bool Estado { get; set; }
}

public class InsumoRequest
{
    [StringLength(100, ErrorMessage = "El código es demasiado largo.")]
    public string Codigo { get; set; }

    [Required(ErrorMessage = "El nombre debe tener entre 2 y 255 letras.")]
    [StringLength(255, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 255 letras.")]
    public string Nombre { get; set; } = "";

    [Range(0, double.MaxValue, ErrorMessage = "El stock mínimo no puede ser negativo.")]
    public decimal StockMinimo { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "El stock inicial no puede ser negativo.")]
    public decimal StockInicial { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La unidad de medida no existe.")]
    public int UnidadMedidaId { get; set; }

    public bool? Estado { get; set; }
}

public class EstadoInsumoRequest
{
    public bool Estado { get; set; }
}
