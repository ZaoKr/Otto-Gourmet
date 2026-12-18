using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/reservas")]
public class ReservasController : ControladorBase
{
    private static readonly string[] EstadosValidos =
    {
        "Pendiente",
        "Confirmada",
        "Cancelada",
        "Completada"
    };

    private static readonly Dictionary<string, string[]> CambiosPermitidos =
        new Dictionary<string, string[]>
        {
            { "Pendiente", new[] { "Confirmada", "Cancelada" } },
            { "Confirmada", new[] { "Completada", "Cancelada" } },
            { "Completada", new string[0] },
            { "Cancelada", new string[0] }
        };

    public ReservasController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<ReservaDto>>> Listar(DateTime? fecha, string estado)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        IQueryable<Reserva> consulta = ConsultaReservas();

        if (!EsPersonal(usuario))
        {
            consulta = consulta.Where(r => r.ClienteId == usuario.Id);
        }

        if (fecha.HasValue)
        {
            DateTime inicio = fecha.Value.Date;
            DateTime fin = inicio.AddDays(1);
            consulta = consulta.Where(r => r.FechaHora >= inicio && r.FechaHora < fin);
        }

        if (!string.IsNullOrWhiteSpace(estado))
        {
            string nombreEstado = estado.Trim();

            if (!EstadosValidos.Contains(nombreEstado))
            {
                return BadRequest(new MensajeDto { Mensaje = "Ese estado de reserva no existe." });
            }

            consulta = consulta.Where(r => r.Estado == nombreEstado);
        }

        List<Reserva> reservas = await consulta
            .OrderBy(r => r.FechaHora)
            .ThenBy(r => r.Id)
            .ToListAsync();

        return Ok(reservas.Select(r => r.ToDto()).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ReservaDto>> Obtener(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        Reserva reserva = await ConsultaReservas().FirstOrDefaultAsync(r => r.Id == id);

        if (reserva == null)
        {
            return NoEncontrado("No existe la reserva.");
        }

        if (!EsPersonal(usuario) && reserva.ClienteId != usuario.Id)
        {
            return ErrorProhibido("No puedes ver la reserva de otra persona.");
        }

        return Ok(reserva.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<ReservaDto>> Crear(ReservaRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos de la reserva." });
        }

        bool personal = EsPersonal(usuario);
        int clienteId;

        if (personal && request.ClienteId.HasValue)
        {
            clienteId = request.ClienteId.Value;
        }
        else if (usuario.Cliente != null)
        {
            clienteId = usuario.Id;
        }
        else if (personal)
        {
            return BadRequest(new MensajeDto { Mensaje = "Indica el cliente de la reserva." });
        }
        else
        {
            return ErrorProhibido("Solo los clientes o el personal pueden crear reservas.");
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        int reservaId;

        try
        {
            bool clienteExiste = await Db.Clientes.AnyAsync(c => c.UsuarioId == clienteId);

            if (!clienteExiste)
            {
                return BadRequest(new MensajeDto { Mensaje = "El cliente no existe." });
            }

            Mesa mesa = null;

            if (request.MesaId.HasValue)
            {
                mesa = await Db.Mesas.FirstOrDefaultAsync(m => m.Id == request.MesaId.Value);
            }
            else if (request.NumeroMesa.HasValue)
            {
                mesa = await Db.Mesas.FirstOrDefaultAsync(m => m.Numero == request.NumeroMesa.Value);
            }

            if (mesa == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "La mesa no existe." });
            }

            if (!mesa.Estado)
            {
                return BadRequest(new MensajeDto { Mensaje = "La mesa no está disponible." });
            }

            if (request.FechaHora <= Reloj.Ahora())
            {
                return BadRequest(new MensajeDto { Mensaje = "La reserva debe ser para una fecha y hora futura." });
            }

            if (request.CantidadPersonas < 1 || request.CantidadPersonas > mesa.Capacidad)
            {
                return BadRequest(new MensajeDto { Mensaje = "La cantidad de personas debe estar entre 1 y " + mesa.Capacidad + "."
                });
            }

            DateTime desde = request.FechaHora.AddHours(-2);
            DateTime hasta = request.FechaHora.AddHours(2);

            bool ocupada = await Db.Reservas.AnyAsync(r =>
                r.MesaId == mesa.Id &&
                r.Estado != "Cancelada" &&
                r.FechaHora >= desde &&
                r.FechaHora <= hasta);

            if (ocupada)
            {
                return Conflict(new MensajeDto { Mensaje = "La mesa ya tiene una reserva en ese horario." });
            }

            Reserva reserva = new Reserva
            {
                ClienteId = clienteId,
                MesaId = mesa.Id,
                FechaHora = request.FechaHora,
                CantidadPersonas = request.CantidadPersonas,
                Estado = "Pendiente"
            };

            Db.Reservas.Add(reserva);
            await Db.SaveChangesAsync();

            reservaId = reserva.Id;
            await transaccion.CommitAsync();
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "La mesa ya tiene una reserva en ese horario. Vuelve a intentarlo."
            });
        }

        Reserva creada = await ConsultaReservas()
            .AsNoTracking()
            .FirstAsync(r => r.Id == reservaId);

        return StatusCode(201, creada.ToDto());
    }

    [HttpPatch("{id}/estado")]
    public async Task<ActionResult<ReservaDto>> CambiarEstado(int id, EstadoReservaRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (request == null || string.IsNullOrWhiteSpace(request.Estado))
        {
            return BadRequest(new MensajeDto { Mensaje = "Escribe el nuevo estado." });
        }

        string nuevoEstado = request.Estado.Trim();

        if (!EstadosValidos.Contains(nuevoEstado))
        {
            return BadRequest(new MensajeDto { Mensaje = "Ese estado de reserva no existe." });
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        try
        {
            Reserva reserva = await ConsultaReservas().FirstOrDefaultAsync(r => r.Id == id);

            if (reserva == null)
            {
                return NoEncontrado("No existe la reserva.");
            }

            bool personal = EsPersonal(usuario);

            if (!personal)
            {
                if (reserva.ClienteId != usuario.Id)
                {
                    return ErrorProhibido("No puedes cambiar la reserva de otra persona.");
                }

                if (nuevoEstado != "Cancelada")
                {
                    return ErrorProhibido("Solo puedes cancelar tus reservas.");
                }
            }

            if (reserva.Estado == nuevoEstado)
            {
                return Ok(reserva.ToDto());
            }

            if (!CambiosPermitidos.TryGetValue(reserva.Estado, out string[] permitidos))
            {
                return BadRequest(new MensajeDto { Mensaje = "La reserva tiene un estado desconocido." });
            }

            if (!permitidos.Contains(nuevoEstado))
            {
                return BadRequest(new MensajeDto { Mensaje = "No se puede pasar de " + reserva.Estado + " a " + nuevoEstado + "."
                });
            }

            reserva.Estado = nuevoEstado;
            await Db.SaveChangesAsync();
            await transaccion.CommitAsync();

            return Ok(reserva.ToDto());
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "La reserva fue actualizada por otra persona. Vuelve a intentarlo."
            });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<MensajeDto>> Eliminar(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsAdmin(usuario))
        {
            return ErrorSoloAdmin();
        }

        Reserva reserva = await Db.Reservas.FindAsync(id);

        if (reserva == null)
        {
            return NoEncontrado("No existe la reserva.");
        }

        Db.Reservas.Remove(reserva);
        await Db.SaveChangesAsync();

        return Ok(new MensajeDto { Mensaje = "Reserva eliminada." });
    }

    private IQueryable<Reserva> ConsultaReservas()
    {
        return Db.Reservas
            .Include(r => r.Cliente)
                .ThenInclude(c => c.Usuario)
            .Include(r => r.Mesa)
            .AsSplitQuery();
    }
}
