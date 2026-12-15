namespace Cafeteria.Api.Dtos;

public class RegistroRequest
{
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public int? GeneroId { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public class SesionDto
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Token { get; set; } = "";
    public DateTime FechaInicio { get; set; }
    public DateTime FechaExpiracion { get; set; }
    public UsuarioDto Usuario { get; set; }
}
