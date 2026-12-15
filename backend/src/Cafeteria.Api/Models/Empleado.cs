using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Cafeteria.Api.Models;
public class Empleado
{
    [Key]
    public int UsuarioId { get; set; }
    public bool Estado { get; set; } = true;
    [ForeignKey("UsuarioId")]
    public Usuario User { get; set; } = null!;
    public ICollection<Empleado_Rol> EmpleadoRoles { get; set; } = new List<Empleado_Rol>();
    public ICollection<CajaTurno> CajaTurnos { get; set; } = new List<CajaTurno>();
}
