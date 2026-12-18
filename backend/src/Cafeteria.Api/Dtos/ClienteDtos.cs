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
    public string RazonSocial { get; set; } = "";
    public string NumeroDocumento { get; set; } = "";
    public string TipoDocumento { get; set; } = "";
}
