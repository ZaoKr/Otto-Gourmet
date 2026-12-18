using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/facturas")]
public class FacturasController : ControladorBase
{
    public FacturasController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet("datos-fiscales")]
    public async Task<ActionResult<List<DatoFiscalDto>>> ListarDatosFiscales(int? clienteId)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        int? idCliente = clienteId;

        if (!EsPersonal(usuario))
        {
            if (usuario.Cliente == null)
            {
                return ErrorProhibido("Solo los clientes pueden consultar sus datos fiscales.");
            }

            if (idCliente.HasValue && idCliente.Value != usuario.Id)
            {
                return ErrorProhibido("No puedes consultar los datos fiscales de otra persona.");
            }

            idCliente = usuario.Id;
        }
        else if (!idCliente.HasValue)
        {
            return BadRequest(new MensajeDto { Mensaje = "Indica el cliente." });
        }

        bool clienteExiste = await Db.Clientes.AnyAsync(c => c.UsuarioId == idCliente.Value);

        if (!clienteExiste)
        {
            return NoEncontrado("No existe el cliente.");
        }

        List<DatoFiscalDto> datos = await Db.DatosFiscales
            .AsNoTracking()
            .Where(d => d.ClienteId == idCliente.Value)
            .OrderBy(d => d.Id)
            .Select(d => new DatoFiscalDto
            {
                Id = d.Id,
                ClienteId = d.ClienteId,
                RazonSocial = d.RazonSocial,
                NumeroDocumento = d.NumeroDocumento,
                TipoDocumento = d.TipoDocumento
            })
            .ToListAsync();

        return Ok(datos);
    }

    [HttpPost("datos-fiscales")]
    public async Task<ActionResult<DatoFiscalDto>> CrearDatoFiscal(DatoFiscalRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (usuario.Cliente == null)
        {
            return ErrorProhibido("Solo los clientes pueden registrar datos fiscales.");
        }

        string error = ValidarDatoFiscal(request, out string razonSocial, out string numeroDocumento, out string tipoDocumento);

        if (error != null)
        {
            return BadRequest(new MensajeDto { Mensaje = error });
        }

        bool existe = await Db.DatosFiscales.AnyAsync(d =>
            d.ClienteId == usuario.Id &&
            d.NumeroDocumento == numeroDocumento);

        if (existe)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya tienes un dato fiscal con ese número de documento." });
        }

        DatoFiscal dato = new DatoFiscal
        {
            ClienteId = usuario.Id,
            RazonSocial = razonSocial,
            NumeroDocumento = numeroDocumento,
            TipoDocumento = tipoDocumento
        };

        Db.DatosFiscales.Add(dato);

        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya tienes un dato fiscal con ese número de documento." });
        }

        return StatusCode(201, dato.ToDto());
    }

    [HttpPut("datos-fiscales/{id}")]
    public async Task<ActionResult<DatoFiscalDto>> EditarDatoFiscal(int id, DatoFiscalRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        DatoFiscal dato = await Db.DatosFiscales.FindAsync(id);

        if (dato == null)
        {
            return NoEncontrado("No existe el dato fiscal.");
        }

        if (!EsPersonal(usuario) && dato.ClienteId != usuario.Id)
        {
            return ErrorProhibido("No puedes editar los datos fiscales de otra persona.");
        }

        string error = ValidarDatoFiscal(request, out string razonSocial, out string numeroDocumento, out string tipoDocumento);

        if (error != null)
        {
            return BadRequest(new MensajeDto { Mensaje = error });
        }

        bool existe = await Db.DatosFiscales.AnyAsync(d =>
            d.Id != id &&
            d.ClienteId == dato.ClienteId &&
            d.NumeroDocumento == numeroDocumento);

        if (existe)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe otro dato fiscal con ese número de documento." });
        }

        dato.RazonSocial = razonSocial;
        dato.NumeroDocumento = numeroDocumento;
        dato.TipoDocumento = tipoDocumento;

        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe otro dato fiscal con ese número de documento." });
        }

        return Ok(dato.ToDto());
    }

    [HttpDelete("datos-fiscales/{id}")]
    public async Task<ActionResult<MensajeDto>> EliminarDatoFiscal(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        DatoFiscal dato = await Db.DatosFiscales.FindAsync(id);

        if (dato == null)
        {
            return NoEncontrado("No existe el dato fiscal.");
        }

        if (!EsAdmin(usuario) && dato.ClienteId != usuario.Id)
        {
            return ErrorProhibido("No puedes borrar los datos fiscales de otra persona.");
        }

        bool tieneFacturas = await Db.Facturas.AnyAsync(f => f.DatoFiscalId == id);

        if (tieneFacturas)
        {
            return Conflict(new MensajeDto { Mensaje = "No puedes borrar estos datos fiscales porque ya tienen facturas asociadas."
            });
        }

        Db.DatosFiscales.Remove(dato);
        await Db.SaveChangesAsync();

        return Ok(new MensajeDto { Mensaje = "Dato fiscal eliminado." });
    }

    [HttpGet]
    public async Task<ActionResult<List<FacturaDto>>> Listar(int? pagoId)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        IQueryable<Factura> consulta = ConsultaFacturas();

        if (!EsPersonal(usuario))
        {
            consulta = consulta.Where(f => f.Pago.Pedido.IdCliente == usuario.Id);
        }

        if (pagoId.HasValue)
        {
            consulta = consulta.Where(f => f.PagoId == pagoId.Value);
        }

        List<Factura> facturas = await consulta
            .OrderByDescending(f => f.FechaEmision)
            .ThenByDescending(f => f.Id)
            .ToListAsync();

        return Ok(facturas.Select(f => f.ToDto()).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<FacturaDto>> Obtener(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        Factura factura = await ConsultaFacturas().FirstOrDefaultAsync(f => f.Id == id);

        if (factura == null)
        {
            return NoEncontrado("No existe la factura.");
        }

        if (!EsPersonal(usuario) && factura.Pago.Pedido.IdCliente != usuario.Id)
        {
            return ErrorProhibido("No puedes ver la factura de otra persona.");
        }

        return Ok(factura.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<FacturaDto>> Crear(FacturaRequest request)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (request == null || request.PagoId <= 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "Falta indicar el pago." });
        }

        Pago pago = await Db.Pagos
            .Include(p => p.Factura)
            .Include(p => p.Pedido)
            .FirstOrDefaultAsync(p => p.Id == request.PagoId);

        if (pago == null)
        {
            return NoEncontrado("No existe el pago.");
        }

        if (!pago.Estado)
        {
            return BadRequest(new MensajeDto { Mensaje = "El pago está anulado." });
        }

        if (pago.Factura != null)
        {
            return Conflict(new MensajeDto { Mensaje = "El pago ya tiene una factura." });
        }

        if (pago.Pedido.IdCliente == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "El pedido no tiene un cliente asociado." });
        }

        int clienteId = pago.Pedido.IdCliente.Value;
        bool personal = EsPersonal(usuario);

        if (!personal && clienteId != usuario.Id)
        {
            return ErrorProhibido("No puedes facturar el pago de otra persona.");
        }

        await using var transaccion = await Db.Database.BeginTransactionAsync();

        DatoFiscal dato;

        if (request.DatoFiscalId.HasValue)
        {
            dato = await Db.DatosFiscales
                .FirstOrDefaultAsync(d => d.Id == request.DatoFiscalId.Value);

            if (dato == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "Los datos fiscales indicados no existen." });
            }

            if (dato.ClienteId != clienteId)
            {
                return BadRequest(new MensajeDto { Mensaje = "Los datos fiscales no pertenecen al cliente del pedido." });
            }
        }
        else if (request.DatoFiscal != null)
        {
            string error = ValidarDatoFiscal(request.DatoFiscal, out string razonSocial, out string numeroDocumento, out string tipoDocumento);

            if (error != null)
            {
                return BadRequest(new MensajeDto { Mensaje = error });
            }

            dato = await Db.DatosFiscales.FirstOrDefaultAsync(d =>
                d.ClienteId == clienteId &&
                d.NumeroDocumento == numeroDocumento);

            if (dato == null)
            {
                dato = new DatoFiscal
                {
                    ClienteId = clienteId,
                    RazonSocial = razonSocial,
                    NumeroDocumento = numeroDocumento,
                    TipoDocumento = tipoDocumento
                };

                Db.DatosFiscales.Add(dato);

                try
                {
                    await Db.SaveChangesAsync();
                }
                catch (DbUpdateException)
                {
                    await transaccion.RollbackAsync();

                    return Conflict(new MensajeDto
                    {
                        Mensaje = "Ya existe un dato fiscal con ese número de documento para el cliente."
                    });
                }
            }
        }
        else
        {
            dato = await Db.DatosFiscales
                .Where(d => d.ClienteId == clienteId)
                .OrderBy(d => d.Id)
                .FirstOrDefaultAsync();

            if (dato == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "El cliente no tiene datos fiscales. Envíalos en la solicitud."
                });
            }
        }

        DateTime ahora = Reloj.Ahora();

        Factura factura = new Factura
        {
            PagoId = pago.Id,
            DatoFiscalId = dato.Id,
            NumeroFactura = "FAC-" + ahora.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(),
            CodigoControl = Guid.NewGuid().ToString("N").ToUpperInvariant(),
            FechaEmision = ahora,
            Estado = true
        };

        try
        {
            Db.Facturas.Add(factura);
            await Db.SaveChangesAsync();
            await transaccion.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto { Mensaje = "El pago ya tiene una factura." });
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto
            {
                Mensaje = "Otra persona está facturando este pago. Vuelve a intentarlo."
            });
        }

        Factura creada = await ConsultaFacturas()
            .AsNoTracking()
            .FirstAsync(f => f.Id == factura.Id);

        return StatusCode(201, creada.ToDto());
    }

    [HttpPatch("{id}/anular")]
    public async Task<ActionResult<FacturaDto>> Anular(int id)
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

        Factura factura = await ConsultaFacturas().FirstOrDefaultAsync(f => f.Id == id);

        if (factura == null)
        {
            return NoEncontrado("No existe la factura.");
        }

        if (!factura.Estado)
        {
            return BadRequest(new MensajeDto { Mensaje = "La factura ya está anulada." });
        }

        factura.Estado = false;
        await Db.SaveChangesAsync();

        return Ok(factura.ToDto());
    }

    private IQueryable<Factura> ConsultaFacturas()
    {
        return Db.Facturas
            .Include(f => f.DatoFiscal)
            .Include(f => f.Pago)
                .ThenInclude(p => p.Pedido)
            .AsSplitQuery();
    }

    private static string ValidarDatoFiscal(
        DatoFiscalRequest request,
        out string razonSocial,
        out string numeroDocumento,
        out string tipoDocumento)
    {
        razonSocial = (request?.RazonSocial ?? "").Trim();
        numeroDocumento = (request?.NumeroDocumento ?? "").Trim();
        tipoDocumento = (request?.TipoDocumento ?? "").Trim();

        if (razonSocial.Length < 2 || razonSocial.Length > 255)
        {
            return "La razón social debe tener entre 2 y 255 caracteres.";
        }

        if (numeroDocumento.Length < 3 || numeroDocumento.Length > 50)
        {
            return "El número de documento debe tener entre 3 y 50 caracteres.";
        }

        if (tipoDocumento.Length < 2 || tipoDocumento.Length > 50)
        {
            return "El tipo de documento debe tener entre 2 y 50 caracteres.";
        }

        return null;
    }
}
