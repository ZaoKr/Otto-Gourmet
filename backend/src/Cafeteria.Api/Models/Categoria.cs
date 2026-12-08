using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Cafeteria.Api.Models;

public class Categoria
{
    [Key]
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Slug {get; set;}
    public string Descripcion { get; set; } = "";
    public bool Estado { get; set; } = true;
    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
}
