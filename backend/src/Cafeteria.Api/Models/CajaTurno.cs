namespace Cafeteria.Api.Models;

public class CajaTurno
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime FechaApertura { get; set; }
    public DateTime? FechaCierre { get; set; }
    public decimal MontoInicial { get; set; }
    public decimal? MontoFinalDeclarado { get; set; }
    public string Estado { get; set; } = "Abierta";
    public Empleado Empleado { get; set; }
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
}
