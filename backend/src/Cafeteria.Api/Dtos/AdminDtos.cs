namespace Cafeteria.Api.Dtos;

public class AdminResumenDto
{
    public int PedidosHoy { get; set; }
    public decimal VentasHoy { get; set; }
    public int Pendientes { get; set; }
    public int EnPreparacion { get; set; }
    public int Listos { get; set; }
    public int Clientes { get; set; }
    public int Productos { get; set; }
    public List<TopProductoDto> TopProductos { get; set; } = new();
}

public class TopProductoDto
{
    public string Nombre { get; set; } = "";
    public int Cantidad { get; set; }
}
