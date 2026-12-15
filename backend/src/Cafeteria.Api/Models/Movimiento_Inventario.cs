namespace Cafeteria.Api.Models;
public class MovimientoInventario
{
    public int Id { get; set; }
    public int InsumoId { get; set; }
    public Insumo Insumo { get; set; } = null!;
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public decimal Cantidad { get; set; }
    public string TipoMovimiento { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string? Descripcion { get; set; }
}
