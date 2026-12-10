using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Models;

public class Producto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Codigo { get; set;}="";
    public string Descripcion { get; set; } = "";
    public decimal Precio { get; set; }
    public string ImgUrl { get; set; }
    public bool Disponible { get; set; } = true;
    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; }
    public ICollection<Receta_Ingrediente> RecetaIngredientes { get; set; } = new List<Receta_Ingrediente>();
    public ICollection<PedidoItem> PedidoItems { get; set; } = new List<PedidoItem>();
}
