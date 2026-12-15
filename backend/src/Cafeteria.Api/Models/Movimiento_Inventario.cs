namespace Cafeteria.Api.Models;

public class MovimientoInventario
{
    public int Id { get; set; }
    public int InsumoId { get; set; }
    public int UsuarioId { get; set; }
    public string TipoMovimiento { get; set; } = "";
    public decimal Cantidad { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string Motivo { get; set; } = "";
    public Insumo Insumo { get; set; }
    public Usuario Usuario { get; set; }
}
