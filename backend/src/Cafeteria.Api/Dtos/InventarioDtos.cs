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
    public int InsumoId { get; set; }
    public string TipoMovimiento { get; set; } = "";
    public decimal Cantidad { get; set; }
    public string Motivo { get; set; } = "";
}
