namespace Cafeteria.Api.Models;
public class Insumo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Codigo { get; set; } = "";
    public decimal Stock { get; set; }
    public decimal StockMinimo { get; set; }
    public bool Estado { get; set; } = true;
    public int UnidadMedidaId { get; set; }
    public Unidad_Medida UnidadMedida { get; set; } = null!;
    public ICollection<Receta_Ingrediente> Receta_Ingredientes { get; set; } = new List<Receta_Ingrediente>();
    public ICollection<MovimientoInventario> MovimientosInventario { get; set; } = new List<MovimientoInventario>();
}
