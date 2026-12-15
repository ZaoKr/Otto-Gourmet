namespace Cafeteria.Api.Models;
public class Mesa
{
    public int Id { get; set; }
    public int Capacidad { get; set; } = 0;
    public int? Numero { get; set; } 
    public bool Estado { get; set; } = true;
    public ICollection<PedidoMesa> PedidoMesas { get; set; } = new List<PedidoMesa>();
    public ICollection<Reserva>? Reservas { get; set; } = new List<Reserva>();
}