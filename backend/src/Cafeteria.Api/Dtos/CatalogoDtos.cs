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
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; }
    public bool? Estado { get; set; }
}
