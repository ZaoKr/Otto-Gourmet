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
    public int NumeroMesa { get; set; }
    public int Capacidad { get; set; }
    public bool? Estado { get; set; }
}

public class EstadoMesaRequest
{
    public bool Estado { get; set; }
}
