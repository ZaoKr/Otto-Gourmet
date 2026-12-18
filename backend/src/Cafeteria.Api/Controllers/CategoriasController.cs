using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/categorias")]
public class CategoriasController : ControladorBase
{
    public CategoriasController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoriaDto>>> Listar()
    {
        List<CategoriaDto> categorias = await Db.Categorias
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Slug = c.Slug,
                Descripcion = c.Descripcion ?? "",
                Estado = c.Estado,
                CantidadProductos = c.Productos.Count
            })
            .ToListAsync();

        return Ok(categorias);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CategoriaDto>> Obtener(int id)
    {
        CategoriaDto categoria = await Db.Categorias
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoriaDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Slug = c.Slug,
                Descripcion = c.Descripcion ?? "",
                Estado = c.Estado,
                CantidadProductos = c.Productos.Count
            })
            .FirstOrDefaultAsync();

        if (categoria == null)
        {
            return NoEncontrado("No existe la categoría.");
        }

        return Ok(categoria);
    }

    [HttpPost]
    public async Task<ActionResult<CategoriaDto>> Crear(CategoriaRequest request)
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
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos de la categoría." });
        }

        string nombre = (request.Nombre ?? "").Trim();

        if (nombre.Length < 2 || nombre.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El nombre debe tener entre 2 y 255 letras." });
        }

        bool existe = await Db.Categorias
            .AnyAsync(c => c.Nombre.ToLower() == nombre.ToLower());

        if (existe)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe una categoría con ese nombre." });
        }

        Categoria categoria = new Categoria
        {
            Nombre = nombre,
            Slug = await GenerarSlugUnico(nombre, 0),
            Descripcion = (request.Descripcion ?? "").Trim(),
            Estado = request.Estado ?? true
        };

        Db.Categorias.Add(categoria);
        await Db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = categoria.Id }, categoria.ToDto());
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<CategoriaDto>> Editar(int id, CategoriaRequest request)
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

        Categoria categoria = await Db.Categorias.FindAsync(id);

        if (categoria == null)
        {
            return NoEncontrado("No existe la categoría.");
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos de la categoría." });
        }

        string nombre = (request.Nombre ?? "").Trim();

        if (nombre.Length < 2 || nombre.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El nombre debe tener entre 2 y 255 letras." });
        }

        bool existe = await Db.Categorias
            .AnyAsync(c => c.Id != id && c.Nombre.ToLower() == nombre.ToLower());

        if (existe)
        {
            return Conflict(new MensajeDto { Mensaje = "Ya existe otra categoría con ese nombre." });
        }

        categoria.Nombre = nombre;
        categoria.Slug = await GenerarSlugUnico(nombre, id);

        if (request.Descripcion != null)
        {
            categoria.Descripcion = request.Descripcion.Trim();
        }

        if (request.Estado.HasValue)
        {
            categoria.Estado = request.Estado.Value;
        }

        await Db.SaveChangesAsync();

        int cantidadProductos = await Db.Productos.CountAsync(p => p.CategoriaId == categoria.Id);

        return Ok(categoria.ToDto(cantidadProductos));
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

        Categoria categoria = await Db.Categorias.FindAsync(id);

        if (categoria == null)
        {
            return NoEncontrado("No existe la categoría.");
        }

        bool tieneProductos = await Db.Productos.AnyAsync(p => p.CategoriaId == id);

        if (tieneProductos)
        {
            return Conflict(new MensajeDto { Mensaje = "No puedes borrar la categoría porque todavía tiene productos."
            });
        }

        Db.Categorias.Remove(categoria);
        await Db.SaveChangesAsync();

        return Ok(new MensajeDto { Mensaje = "Categoría eliminada." });
    }

    private async Task<string> GenerarSlugUnico(string nombre, int excluirId)
    {
        string baseSlug = Slugify(nombre);
        string candidato = baseSlug;
        int sufijo = 2;

        while (await Db.Categorias.AnyAsync(c => c.Id != excluirId && c.Slug == candidato))
        {
            candidato = baseSlug + "-" + sufijo;
            sufijo++;
        }

        return candidato;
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
            sinTildes.ToString().ToLowerInvariant(),
            "[^a-z0-9]+",
            "-"
        ).Trim('-');

        return limpio.Length > 0 ? limpio : "categoria";
    }
}
