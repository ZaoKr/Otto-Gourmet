using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/insumos")]
public class InsumosController : ControladorBase
{
    public InsumosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<InsumoDto>>> Listar(string buscar, int? unidadMedidaId, bool? estado)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        IQueryable<Insumo> consulta = Db.Insumos
            .AsNoTracking()
            .Include(i => i.UnidadMedida)
            .Include(i => i.MovimientosInventario);

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            string texto = buscar.Trim().ToLower();

            consulta = consulta.Where(i =>
                i.Nombre.ToLower().Contains(texto) ||
                i.Codigo.ToLower().Contains(texto));
        }

        if (unidadMedidaId.HasValue)
        {
            consulta = consulta.Where(i => i.UnidadMedidaId == unidadMedidaId.Value);
        }

        if (estado.HasValue)
        {
            consulta = consulta.Where(i => i.Estado == estado.Value);
        }

        List<Insumo> insumos = await consulta
            .OrderBy(i => i.Nombre)
            .ToListAsync();

        return Ok(insumos.Select(i => i.ToDto()).ToList());
    }

    [HttpGet("unidades")]
    public async Task<ActionResult<List<UnidadMedidaDto>>> Unidades()
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        List<UnidadMedidaDto> unidades = await Db.UnidadesMedida
            .AsNoTracking()
            .OrderBy(u => u.Nombre)
            .Select(u => new UnidadMedidaDto
            {
                Id = u.Id,
                Nombre = u.Nombre,
                Abreviatura = u.Abreviatura
            })
            .ToListAsync();

        return Ok(unidades);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<InsumoDto>> Obtener(int id)
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        if (!EsPersonal(usuario))
        {
            return ErrorSoloEmpleado();
        }

        Insumo insumo = await Db.Insumos
            .AsNoTracking()
            .Include(i => i.UnidadMedida)
            .Include(i => i.MovimientosInventario)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (insumo == null)
        {
            return NoEncontrado("No existe el insumo.");
        }

        return Ok(insumo.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<InsumoDto>> Crear(InsumoRequest request)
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

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos del insumo." });
        }

        string nombre = (request.Nombre ?? "").Trim();
        string codigo = (request.Codigo ?? "").Trim();

        if (nombre.Length < 2 || nombre.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El nombre debe tener entre 2 y 255 letras." });
        }

        if (request.StockMinimo < 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El stock mínimo no puede ser negativo." });
        }

        if (request.StockInicial < 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El stock inicial no puede ser negativo." });
        }

        Unidad_Medida unidad = await Db.UnidadesMedida.FindAsync(request.UnidadMedidaId);

        if (unidad == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "La unidad de medida no existe." });
        }

        bool nombreExiste = await Db.Insumos.AnyAsync(i => i.Nombre.ToLower() == nombre.ToLower());

        if (nombreExiste)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe un insumo con ese nombre." });
        }

        if (codigo.Length > 100)
        {
            return BadRequest(new MensajeDto { Mensaje = "El código es demasiado largo." });
        }

        if (codigo.Length > 0)
        {
            bool codigoExiste = await Db.Insumos.AnyAsync(i => i.Codigo == codigo);

            if (codigoExiste)
            {
                return Conflict(new MensajeDto { Mensaje = "Ya existe un insumo con ese código." });
            }
        }
        else
        {
            codigo = await GenerarCodigoUnico(nombre);
        }

        Insumo insumo = new Insumo
        {
            Codigo = codigo,
            Nombre = nombre,
            Stock = Math.Round(request.StockInicial, 3),
            StockMinimo = Math.Round(request.StockMinimo, 3),
            UnidadMedidaId = unidad.Id,
            UnidadMedida = unidad,
            Estado = request.Estado ?? true
        };

        Db.Insumos.Add(insumo);

        await using var transaccion = await Db.Database.BeginTransactionAsync();

        try
        {
            await Db.SaveChangesAsync();

            if (request.StockInicial > 0)
            {
                Db.MovimientosInventario.Add(new MovimientoInventario
                {
                    InsumoId = insumo.Id,
                    UsuarioId = usuario.Id,
                    TipoMovimiento = "Entrada",
                    Cantidad = Math.Round(request.StockInicial, 3),
                    Fecha = Reloj.Ahora(),
                    Descripcion = "Stock inicial"
                });

                await Db.SaveChangesAsync();
            }

            await transaccion.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await transaccion.RollbackAsync();

            return Conflict(new MensajeDto { Mensaje = "Ya existe un insumo con ese nombre o código." });
        }

        Insumo creado = await Db.Insumos
            .AsNoTracking()
            .Include(i => i.UnidadMedida)
            .Include(i => i.MovimientosInventario)
            .FirstAsync(i => i.Id == insumo.Id);

        return StatusCode(201, creado.ToDto());
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<InsumoDto>> Editar(int id, InsumoRequest request)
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

        Insumo insumo = await Db.Insumos
            .Include(i => i.UnidadMedida)
            .Include(i => i.MovimientosInventario)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (insumo == null)
        {
            return NoEncontrado("No existe el insumo.");
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos del insumo." });
        }

        string nombre = (request.Nombre ?? "").Trim();
        string codigo = (request.Codigo ?? "").Trim();

        if (nombre.Length < 2 || nombre.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El nombre debe tener entre 2 y 255 letras." });
        }

        if (request.StockMinimo < 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El stock mínimo no puede ser negativo." });
        }

        Unidad_Medida unidad = await Db.UnidadesMedida.FindAsync(request.UnidadMedidaId);

        if (unidad == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "La unidad de medida no existe." });
        }

        bool nombreExiste = await Db.Insumos
            .AnyAsync(i => i.Id != id && i.Nombre.ToLower() == nombre.ToLower());

        if (nombreExiste)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe otro insumo con ese nombre." });
        }

        if (codigo.Length > 0 && codigo != insumo.Codigo)
        {
            if (codigo.Length > 100)
            {
                return BadRequest(new MensajeDto { Mensaje = "El código es demasiado largo." });
            }

            bool codigoExiste = await Db.Insumos.AnyAsync(i => i.Id != id && i.Codigo == codigo);

            if (codigoExiste)
            {
                return Conflict(new MensajeDto { Mensaje = "Ya existe otro insumo con ese código." });
            }

            insumo.Codigo = codigo;
        }

        insumo.Nombre = nombre;
        insumo.StockMinimo = Math.Round(request.StockMinimo, 3);
        insumo.UnidadMedidaId = unidad.Id;
        insumo.UnidadMedida = unidad;

        if (request.Estado.HasValue)
        {
            insumo.Estado = request.Estado.Value;
        }

        await Db.SaveChangesAsync();

        return Ok(insumo.ToDto());
    }

    [HttpPatch("{id}/estado")]
    public async Task<ActionResult<InsumoDto>> CambiarEstado(int id, EstadoInsumoRequest request)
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

        Insumo insumo = await Db.Insumos
            .Include(i => i.UnidadMedida)
            .Include(i => i.MovimientosInventario)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (insumo == null)
        {
            return NoEncontrado("No existe el insumo.");
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Falta indicar el estado del insumo." });
        }

        insumo.Estado = request.Estado;
        await Db.SaveChangesAsync();

        return Ok(insumo.ToDto());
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

        Insumo insumo = await Db.Insumos.FindAsync(id);

        if (insumo == null)
        {
            return NoEncontrado("No existe el insumo.");
        }

        bool tieneRecetas = await Db.RecetasIngredientes.AnyAsync(r => r.InsumoId == id);
        bool tieneMovimientos = await Db.MovimientosInventario.AnyAsync(m => m.InsumoId == id);

        if (tieneRecetas || tieneMovimientos)
        {
            return Conflict(new MensajeDto { Mensaje = "No puedes borrar el insumo porque tiene recetas o movimientos de inventario. " +
                          "Márcalo como inactivo."
            });
        }

        Db.Insumos.Remove(insumo);
        await Db.SaveChangesAsync();

        return Ok(new MensajeDto { Mensaje = "Insumo eliminado." });
    }

    private async Task<string> GenerarCodigoUnico(string nombre)
    {
        string baseCodigo = "INS-" + Slugify(nombre);
        string candidato = baseCodigo;
        int sufijo = 2;

        while (await Db.Insumos.AnyAsync(i => i.Codigo == candidato))
        {
            candidato = baseCodigo + "-" + sufijo;
            sufijo++;
        }

        return candidato.Length > 100 ? candidato.Substring(0, 100) : candidato;
    }

    private static string Slugify(string texto)
    {
        string normalizado = texto.Normalize(NormalizationForm.FormD);
        StringBuilder sinTildes = new StringBuilder();

        foreach (char c in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sinTildes.Append(c);
            }
        }

        string limpio = Regex.Replace(
            sinTildes.ToString().ToUpperInvariant(),
            "[^A-Z0-9]+",
            "-"
        ).Trim('-');

        if (limpio.Length == 0)
        {
            return "INSUMO";
        }

        return limpio.Length > 90 ? limpio.Substring(0, 90) : limpio;
    }
}
