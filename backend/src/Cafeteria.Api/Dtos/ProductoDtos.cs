namespace Cafeteria.Api.Dtos;

public class ProductoDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public decimal Precio { get; set; }
    public string ImgUrl { get; set; } = "";
    public bool Disponible { get; set; }
    public int CategoriaId { get; set; }
    public CategoriaDto Categoria { get; set; }
    public List<RecetaIngredienteDto> Receta { get; set; } = new();
}

public class ProductoRequest
{
    public string Codigo { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public decimal Precio { get; set; }
    public string ImgUrl { get; set; } = "";
    public bool Disponible { get; set; } = true;
    public int CategoriaId { get; set; }
}

public class DisponibilidadRequest
{
    public bool Disponible { get; set; }
}

public class RecetaIngredienteDto
{
    public int ProductoId { get; set; }
    public int InsumoId { get; set; }
    public string Insumo { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public string Abreviatura { get; set; } = "";
    public decimal CantidadRequerida { get; set; }
}

public class RecetaIngredienteRequest
{
    public int InsumoId { get; set; }
    public decimal CantidadRequerida { get; set; }
}
