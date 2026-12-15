namespace Cafeteria.Api.Models;
public class MovimientoInventario
{
    public int Id { get; set; }
    public int InsumoId { get; set; }
    public Insumo Insumo { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; }
    public int Cantidad { get; set; }
    public string TipoMovimiento { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string Descripcion { get; set; }
}