namespace Cafeteria.Api.Models;

public class Cliente
{
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; }
    public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
    public ICollection<DatoFiscal> DatosFiscales { get; set; } = new List<DatoFiscal>();
    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
}
