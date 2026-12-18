using System.ComponentModel.DataAnnotations.Schema;

namespace Cafeteria.Api.Models;

public class PedidoItemNota
{
    public int Id { get; set; }
    public int PedidoItemId { get; set; }
    [ForeignKey("PedidoItemId")]
    public PedidoItem PedidoItem { get; set; }
    public string Nota { get; set; } = "";
}
