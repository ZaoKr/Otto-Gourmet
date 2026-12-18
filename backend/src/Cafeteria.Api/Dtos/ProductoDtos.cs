using System.ComponentModel.DataAnnotations;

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
    [StringLength(255, ErrorMessage = "El código es demasiado largo.")]
    public string Codigo { get; set; }

    [Required(ErrorMessage = "El nombre debe tener entre 2 y 255 letras.")]
    [StringLength(255, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 255 letras.")]
    public string Nombre { get; set; } = "";

    [StringLength(255, ErrorMessage = "La descripción o la imagen son demasiado largas.")]
    public string Descripcion { get; set; } = "";

    [Range(0.01, double.MaxValue, ErrorMessage = "El precio debe ser mayor a cero.")]
    public decimal Precio { get; set; }

    [StringLength(255, ErrorMessage = "La descripción o la imagen son demasiado largas.")]
    public string ImgUrl { get; set; } = "";

    public bool Disponible { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "La categoría no existe.")]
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
    [Range(1, int.MaxValue, ErrorMessage = "Uno de los insumos no es válido.")]
    public int InsumoId { get; set; }

    [Range(0.001, double.MaxValue, ErrorMessage = "La cantidad de cada insumo debe ser mayor a cero.")]
    public decimal CantidadRequerida { get; set; }
}
