namespace Cafeteria.Api.Models;

public class Empleado
{
    public int UsuarioId { get; set; }
    public bool Activo { get; set; } = true;
    public Usuario Usuario { get; set; }
    public ICollection<Empleado_Rol> EmpleadoRoles { get; set; } = new List<Empleado_Rol>();
    public ICollection<CajaTurno> CajaTurnos { get; set; } = new List<CajaTurno>();
    public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
}
