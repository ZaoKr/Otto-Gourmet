using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Dtos;

public class MesaDto
{
    public int Id { get; set; }
    public int NumeroMesa { get; set; }
    public int Capacidad { get; set; }
    public bool Estado { get; set; }
}

public class MesaRequest
{
    [Range(1, 999, ErrorMessage = "El número de mesa debe estar entre 1 y 999.")]
    public int NumeroMesa { get; set; }

    [Range(1, 50, ErrorMessage = "La capacidad debe estar entre 1 y 50 personas.")]
    public int Capacidad { get; set; }

    public bool? Estado { get; set; }
}

public class EstadoMesaRequest
{
    public bool Estado { get; set; }
}
