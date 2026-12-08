using System.ComponentModel.DataAnnotations.Schema;
namespace Cafeteria.Api.Models;
public class Empleado_Rol
{

    public int EmpleadoId { get; set; }
    [ForeignKey("EmpleadoId")]
    public Empleado Empleado { get; set; }

    public int RolId { get; set; }
    [ForeignKey("RolId")]
    public Rol Rol { get; set; }
}
