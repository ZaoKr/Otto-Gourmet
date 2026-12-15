namespace Cafeteria.Api.Models;

public class Sesion
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Token { get; set; } = "";
    public DateTime FechaInicio { get; set; } = DateTime.Now;
    public DateTime FechaExpiracion { get; set; }
    public Usuario Usuario { get; set; }
}
