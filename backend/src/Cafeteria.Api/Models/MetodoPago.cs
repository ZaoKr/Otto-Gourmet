namespace Cafeteria.Api.Models;

public class MetodoPago
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public ICollection<DetallePago> DetallePagos { get; set; } = new List<DetallePago>();
}
