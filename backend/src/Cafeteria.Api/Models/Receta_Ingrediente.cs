namespace Cafeteria.Api.Models;
public class Receta_Ingrediente
{
    public decimal Cantidad { get; set; }
    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;
    public int InsumoId { get; set; }
    public Insumo Insumo { get; set; } = null!;
}
