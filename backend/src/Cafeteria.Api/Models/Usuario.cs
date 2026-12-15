using System.Text.Json.Serialization;

namespace Cafeteria.Api.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";
    public string Correo { get; set; } = "";
    public int GeneroId { get; set; }
    public Genero Genero { get; set; }
    public Cliente? Cliente { get; set; }
    public Empleado? Empleado { get; set; }

}
