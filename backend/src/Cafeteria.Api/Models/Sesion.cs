using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Cafeteria.Api.Models;

public class Sesion
{
    [Key]
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Token { get; set; } = "";
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public DateTime FechaExpiracion { get; set; } 
    [ForeignKey("UsuarioId")]
    public Usuario Usuario { get; set; }
}
