namespace Cafeteria.Api.Dtos;

public class UsuarioDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Email { get; set; } = "";
    public int? GeneroId { get; set; }
    public string Rol { get; set; } = "";
    public bool EsCliente { get; set; }
    public bool EsEmpleado { get; set; }
}

public class UsuarioResumenDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Email { get; set; } = "";
    public string Rol { get; set; } = "";
}
