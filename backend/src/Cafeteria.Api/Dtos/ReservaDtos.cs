using System.ComponentModel.DataAnnotations;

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

    [Required(ErrorMessage = "La fecha y hora es obligatoria.")]
    public DateTime FechaHora { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La cantidad de personas debe ser mayor a cero.")]
    public int CantidadPersonas { get; set; }
}

public class EstadoReservaRequest
{
    [Required(ErrorMessage = "Escribe el nuevo estado.")]
    [StringLength(50, ErrorMessage = "Ese estado de reserva no existe.")]
    public string Estado { get; set; } = "";
}
