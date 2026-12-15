using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Cafeteria.Api.Models;

public class Cliente
{
    [Key]
    public int UsuarioId { get; set; }
    [ForeignKey("UsuarioId")]
    public Usuario Usuario { get; set; }
    public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
    public ICollection<DatoFiscal> DatosFiscales { get; set; } = new List<DatoFiscal>();
    public ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
}
