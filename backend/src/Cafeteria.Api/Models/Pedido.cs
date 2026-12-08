using System.ComponentModel.DataAnnotations;
using Cafeteria.Api.Data;

namespace Cafeteria.Api.Models;

public class Pedido
{
    [Key]
    public int Id { get; set; }
    public int IdEstado { get; set; }
    public string NotasGenerales { get; set; } = "";
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public int IdMesero { get; set; }
    public int IdCliente { get; set; }
    public ICollection<PedidoItem> Items { get; set; } = new List<PedidoItem>();
}
