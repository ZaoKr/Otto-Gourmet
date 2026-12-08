using System.ComponentModel.DataAnnotations.Schema;
using Cafeteria.Api.Models;
namespace Cafeteria.Api.Models; 
public class Cliente
{
    public int UsuarioId { get; set; }
    [ForeignKey("UsuarioId")]
    public Usuario Usuario { get; set; }
    
}