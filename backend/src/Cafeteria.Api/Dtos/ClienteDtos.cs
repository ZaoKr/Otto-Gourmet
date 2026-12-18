using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Dtos;

public class ClienteDto
{
    public int UsuarioId { get; set; }
    public UsuarioResumenDto Usuario { get; set; }
    public List<DatoFiscalDto> DatosFiscales { get; set; } = new();
}

public class DatoFiscalDto
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string RazonSocial { get; set; } = "";
    public string NumeroDocumento { get; set; } = "";
    public string TipoDocumento { get; set; } = "";
}

public class DatoFiscalRequest
{
    [Required(ErrorMessage = "La razón social debe tener entre 2 y 255 caracteres.")]
    [StringLength(255, MinimumLength = 2, ErrorMessage = "La razón social debe tener entre 2 y 255 caracteres.")]
    public string RazonSocial { get; set; } = "";

    [Required(ErrorMessage = "El número de documento debe tener entre 3 y 50 caracteres.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "El número de documento debe tener entre 3 y 50 caracteres.")]
    public string NumeroDocumento { get; set; } = "";

    [Required(ErrorMessage = "El tipo de documento debe tener entre 2 y 50 caracteres.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "El tipo de documento debe tener entre 2 y 50 caracteres.")]
    public string TipoDocumento { get; set; } = "";
}
