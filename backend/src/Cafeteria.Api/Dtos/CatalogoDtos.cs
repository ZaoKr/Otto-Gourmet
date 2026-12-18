using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Dtos;

public class GeneroDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public class RolDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public bool Estado { get; set; }
}

public class EstadoPedidoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
}

public class MetodoPagoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
}

public class UnidadMedidaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Abreviatura { get; set; } = "";
}

public class CategoriaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public bool Estado { get; set; }
    public int CantidadProductos { get; set; }
}

public class CategoriaRequest
{
    [Required(ErrorMessage = "El nombre debe tener entre 2 y 255 letras.")]
    [StringLength(255, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 255 letras.")]
    public string Nombre { get; set; } = "";

    [StringLength(255, ErrorMessage = "La descripción es demasiado larga.")]
    public string Descripcion { get; set; }

    public bool? Estado { get; set; }
}
