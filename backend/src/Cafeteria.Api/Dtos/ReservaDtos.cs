namespace Cafeteria.Api.Dtos;

public class ReservaDto
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string ClienteNombre { get; set; } = "";
    public int MesaId { get; set; }
    public int NumeroMesa { get; set; }
    public DateTime FechaHora { get; set; }
    public int CantidadPersonas { get; set; }
    public string Estado { get; set; } = "";
}

public class ReservaRequest
{
    public int? ClienteId { get; set; }
    public int? MesaId { get; set; }
    public int? NumeroMesa { get; set; }
    public DateTime FechaHora { get; set; }
    public int CantidadPersonas { get; set; }
}

public class EstadoReservaRequest
{
    public string Estado { get; set; } = "";
}
