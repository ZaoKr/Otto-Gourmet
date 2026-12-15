namespace Cafeteria.Api.Models;

public class EstadoPedido
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
}
