namespace Cafeteria.Api.Models;
public class Rol
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public bool Estado { get; set; } = true;
    public ICollection<Empleado_Rol> EmpleadoRoles { get; set; } = new List<Empleado_Rol>();
}