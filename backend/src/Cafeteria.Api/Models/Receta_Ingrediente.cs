namespace Cafeteria.Api.Models;

public class Receta_Ingrediente
{
    public int ProductoId { get; set; }
    public int InsumoId { get; set; }
    public decimal CantidadRequerida { get; set; }
    public Producto Producto { get; set; }
    public Insumo Insumo { get; set; }
}
