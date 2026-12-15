namespace Cafeteria.Api.Models;

public class PedidoItemNota
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public int ProductoId { get; set; }
    public string Nota { get; set; } = "";
    public PedidoItem PedidoItem { get; set; }
}
