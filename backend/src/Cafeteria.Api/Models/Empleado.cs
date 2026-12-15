using System.ComponentModel.DataAnnotations.Schema;
using Cafeteria.Api.Models;
namespace Cafeteria.Api.Models;
public class Empleado
{
    [Key]
    public bool Estado { get; set; } = true;
    public int UsuarioId { get; set; }
    public Usuario User { get; set; }
    public ICollection<Empleado_Rol> EmpleadoRoles { get; set; } = new List<Empleado_Rol>();
    public ICollection<CajaTurno> CajaTurnos { get; set; } = new List<CajaTurno>();
}
