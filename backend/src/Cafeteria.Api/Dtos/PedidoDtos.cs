using System.ComponentModel.DataAnnotations;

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
    public List<int> NumerosMesa { get; set; } = new();

    [StringLength(50, ErrorMessage = "Ese método de pago no existe.")]
    public string MetodoPago { get; set; } = "Efectivo";

    [StringLength(255, ErrorMessage = "Las observaciones son demasiado largas.")]
    public string Notas { get; set; } = "";

    [Required(ErrorMessage = "El pedido debe tener al menos un producto.")]
    [MinLength(1, ErrorMessage = "El pedido debe tener al menos un producto.")]
    public List<PedidoItemRequest> Items { get; set; } = new();
}

public class PedidoItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Uno de los productos no existe.")]
    public int ProductoId { get; set; }

    [Range(1, 20, ErrorMessage = "La cantidad debe estar entre 1 y 20.")]
    public int Cantidad { get; set; }

    [StringLength(150, ErrorMessage = "Una nota de producto es demasiado larga.")]
    public string Notas { get; set; } = "";
}

public class EstadoRequest
{
    [Required(ErrorMessage = "Escribe el nuevo estado.")]
    [StringLength(50, ErrorMessage = "Ese estado no existe.")]
    public string Estado { get; set; } = "";
}

public class AsignarMesaRequest
{
    public int? NumeroMesa { get; set; }
    public List<int> NumerosMesa { get; set; } = new();
}
