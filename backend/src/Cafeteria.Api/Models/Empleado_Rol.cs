using System.ComponentModel.DataAnnotations.Schema; 
namespace Cafeteria.Api.Models;
public class Empleado_Rol
{

    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; }

    public int RolId { get; set; }
    public Rol Rol { get; set; }
}
