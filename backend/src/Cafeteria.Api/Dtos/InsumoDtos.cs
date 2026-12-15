namespace Cafeteria.Api.Dtos;

public class InsumoDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public decimal Stock { get; set; }
    public decimal StockMinimo { get; set; }
    public int UnidadMedidaId { get; set; }
    public string UnidadMedida { get; set; } = "";
    public string Abreviatura { get; set; } = "";
    public bool Estado { get; set; }
}

public class InsumoRequest
{
    public string Codigo { get; set; }
    public string Nombre { get; set; } = "";
    public decimal StockMinimo { get; set; }
    public decimal StockInicial { get; set; }
    public int UnidadMedidaId { get; set; }
    public bool? Estado { get; set; }
}

public class EstadoInsumoRequest
{
    public bool Estado { get; set; }
}
