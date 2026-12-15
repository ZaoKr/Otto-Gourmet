using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Cafeteria.Api.Data;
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
    public async Task<IActionResult> Listar()
    {
        var categorias = await Db.Categorias
            .OrderBy(c => c.Nombre)
            .Select(c => new
            {
                c.Id,
                c.Nombre,
                cantidadProductos = c.Productos.Count
            })
            .ToListAsync();

        return Ok(categorias);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Obtener(int id)
    {
        Categoria categoria = await Db.Categorias.FindAsync(id);

        if (categoria == null)
        {
            return NotFound(new { mensaje = "No existe la categoría." });
        }

        return Ok(Respuesta(categoria));
    }

    [HttpPost]
    public async Task<IActionResult> Crear(CategoriaRequest request)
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

        string nombre = (request.Nombre ?? "").Trim();

        if (nombre.Length < 2)
        {
            return BadRequest(new { mensaje = "El nombre debe tener al menos 2 letras." });
        }

        bool existe = await Db.Categorias
            .AnyAsync(c => c.Nombre.ToLower() == nombre.ToLower());

        if (existe)
        {
            return Conflict(new { mensaje = "Ya existe una categoría con ese nombre." });
        }

        Categoria categoria = new Categoria
        {
            Nombre = nombre,
            Slug = await GenerarSlugUnico(nombre, 0),
            Descripcion = "",
            Estado = true
        };

        Db.Categorias.Add(categoria);
        await Db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = categoria.Id }, Respuesta(categoria));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(int id, CategoriaRequest request)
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
            return NotFound(new { mensaje = "No existe la categoría." });
        }

        string nombre = (request.Nombre ?? "").Trim();

        if (nombre.Length < 2)
        {
            return BadRequest(new { mensaje = "El nombre debe tener al menos 2 letras." });
        }

        bool existe = await Db.Categorias
            .AnyAsync(c => c.Id != id && c.Nombre.ToLower() == nombre.ToLower());

        if (existe)
        {
            return Conflict(new { mensaje = "Ya existe otra categoría con ese nombre." });
        }

        categoria.Nombre = nombre;
        categoria.Slug = await GenerarSlugUnico(nombre, id);
        await Db.SaveChangesAsync();

        return Ok(Respuesta(categoria));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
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
            return NotFound(new { mensaje = "No existe la categoría." });
        }

        bool tieneProductos = await Db.Productos.AnyAsync(p => p.CategoriaId == id);

        if (tieneProductos)
        {
            return Conflict(new
            {
                mensaje = "No puedes borrar la categoría porque todavía tiene productos."
            });
        }

        Db.Categorias.Remove(categoria);
        await Db.SaveChangesAsync();

        return Ok(new { mensaje = "Categoría eliminada." });
    }

    private static object Respuesta(Categoria categoria)
    {
        return new
        {
            categoria.Id,
            categoria.Nombre,
            categoria.Slug,
            categoria.Descripcion,
            categoria.Estado
        };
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

        string limpio = Regex.Replace(sinTildes.ToString().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

        return limpio.Length > 0 ? limpio : "categoria";
    }
}

public class CategoriaRequest
{
    public string Nombre { get; set; }
}
