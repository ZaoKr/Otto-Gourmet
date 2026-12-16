namespace Cafeteria.Api.Dtos;

public class PedidoDto
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public UsuarioResumenDto Usuario { get; set; }
    public string Tipo { get; set; } = "";
    public int? NumeroMesa { get; set; }
    public string MetodoPago { get; set; } = "";
    public string Estado { get; set; } = "";
    public decimal Total { get; set; }
    public string Notas { get; set; } = "";
    public DateTime CreadoEn { get; set; }
    public List<PedidoItemDto> Items { get; set; } = new();
    public List<PedidoMesaDto> Mesas { get; set; } = new();
}

public class PedidoItemDto
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public int ProductoId { get; set; }
    public ProductoDto Producto { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public string Notas { get; set; } = "";
    public List<PedidoItemNotaDto> NotasDetalle { get; set; } = new();
}

public class PedidoItemNotaDto
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public int ProductoId { get; set; }
    public string Nota { get; set; } = "";
}

public class PedidoMesaDto
{
    public int PedidoId { get; set; }
    public int MesaId { get; set; }
    public int NumeroMesa { get; set; }
    public int Capacidad { get; set; }
}

public class PedidoRequest
{
    public string Tipo { get; set; } = "ParaLlevar";
    public int? NumeroMesa { get; set; }
    public string MetodoPago { get; set; } = "Efectivo";
    public string Notas { get; set; } = "";
    public List<PedidoItemRequest> Items { get; set; } = new();
}

public class PedidoItemRequest
{
    public int ProductoId { get; set; }
    public int Cantidad { get; set; }
    public string Notas { get; set; } = "";
}

public class EstadoRequest
{
    public string Estado { get; set; } = "";
}

public class AsignarMesaRequest
{
    public int? NumeroMesa { get; set; }
}
