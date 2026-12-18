using System.ComponentModel.DataAnnotations;

namespace Cafeteria.Api.Dtos;

public class CajaTurnoDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string Empleado { get; set; } = "";
    public DateTime FechaApertura { get; set; }
    public DateTime? FechaCierre { get; set; }
    public decimal MontoInicial { get; set; }
    public decimal? MontoFinalDeclarado { get; set; }
    public string Estado { get; set; } = "";
    public decimal TotalPagos { get; set; }
    public int CantidadPagos { get; set; }
}

public class AbrirCajaRequest
{
    [Range(0, double.MaxValue, ErrorMessage = "El monto inicial no puede ser negativo.")]
    public decimal MontoInicial { get; set; }
}

public class CerrarCajaRequest
{
    [Range(0, double.MaxValue, ErrorMessage = "El monto final no puede ser negativo.")]
    public decimal MontoFinalDeclarado { get; set; }
}
