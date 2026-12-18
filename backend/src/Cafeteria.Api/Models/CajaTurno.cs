namespace Cafeteria.Api.Models;

public class CajaTurno
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public Empleado Empleado { get; set; }
    public DateTime FechaApertura { get; set; }
    public DateTime? FechaCierre { get; set; }
    public decimal MontoApertura { get; set; }
    public decimal? MontoCierre { get; set; }
    public bool Estado { get; set; }
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
}
