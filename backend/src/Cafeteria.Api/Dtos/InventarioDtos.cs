using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Dtos;

public class MovimientoInventarioDto
{
    public int Id { get; set; }
    public int InsumoId { get; set; }
    public string Insumo { get; set; } = "";
    public int UsuarioId { get; set; }
    public string Usuario { get; set; } = "";
    public string TipoMovimiento { get; set; } = "";
    public decimal Cantidad { get; set; }
    public decimal StockActual { get; set; }
    public DateTime Fecha { get; set; }
    public string Motivo { get; set; } = "";
}

public class MovimientoInventarioRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "El insumo no existe.")]
    public int InsumoId { get; set; }

    [Required(ErrorMessage = "El tipo debe ser Entrada, Salida o Ajuste.")]
    [StringLength(20, ErrorMessage = "El tipo debe ser Entrada, Salida o Ajuste.")]
    public string TipoMovimiento { get; set; } = "";

    public decimal Cantidad { get; set; }

    [StringLength(255, ErrorMessage = "El motivo es demasiado largo.")]
    public string Motivo { get; set; } = "";
}
