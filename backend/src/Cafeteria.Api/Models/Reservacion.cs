namespace Cafeteria.Api.Models;

public class Reserva
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; }
    public int MesaId { get; set; }
    public Mesa Mesa { get; set; }
    public DateTime FechaHora { get; set; }
    public int CantidadPersonas { get; set; }
    public string Estado { get; set; } = "Pendiente";
}
