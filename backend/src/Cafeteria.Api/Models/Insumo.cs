namespace Cafeteria.Api.Models;

public class Insumo
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal StockMinimo { get; set; }
    public int UnidadMedidaId { get; set; }
    public bool Estado { get; set; } = true;
    public Unidad_Medida UnidadMedida { get; set; }
    public ICollection<Receta_Ingrediente> RecetaIngredientes { get; set; } = new List<Receta_Ingrediente>();
    public ICollection<MovimientoInventario> MovimientosInventario { get; set; } = new List<MovimientoInventario>();
}
