namespace Cafeteria.Api.Models;

public class Unidad_Medida
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Abreviatura { get; set; } = "";
    public ICollection<Insumo> Insumos { get; set; } = new List<Insumo>();
}
