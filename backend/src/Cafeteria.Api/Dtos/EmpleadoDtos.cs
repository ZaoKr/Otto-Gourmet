namespace Cafeteria.Api.Dtos;

public class EmpleadoDto
{
    public int UsuarioId { get; set; }
    public bool Activo { get; set; }
    public UsuarioResumenDto Usuario { get; set; }
    public List<EmpleadoRolDto> Roles { get; set; } = new();
}

public class EmpleadoRolDto
{
    public int EmpleadoId { get; set; }
    public int RolId { get; set; }
    public string Rol { get; set; } = "";
}

public class EmpleadoRolesRequest
{
    public List<int> RolIds { get; set; } = new();
}
