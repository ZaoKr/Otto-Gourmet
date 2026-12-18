using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Dtos;

public class RegistroRequest
{
    [Required(ErrorMessage = "Escribe tu nombre.")]
    [StringLength(255, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 255 letras.")]
    public string Nombre { get; set; } = "";

    [StringLength(255, ErrorMessage = "El apellido es demasiado largo.")]
    public string Apellido { get; set; } = "";

    [Required(ErrorMessage = "Escribe un correo válido.")]
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
    [StringLength(255, ErrorMessage = "El correo es demasiado largo.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    public string Password { get; set; } = "";

    public int? GeneroId { get; set; }
}

public class LoginRequest
{
    [Required(ErrorMessage = "Escribe tu correo.")]
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Escribe tu contraseña.")]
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
