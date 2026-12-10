using System.ComponentModel.DataAnnotations.Schema;
using Cafeteria.Api.Models;
namespace Cafeteria.Api.Models; 
public class Cliente
{
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public ICollection<Pedido>? Pedidos { get; set; }
    public ICollection<DatoFiscal>? DatosFiscales { get; set; }
    public ICollection<Reserva>? Reservas { get; set; }
    
}