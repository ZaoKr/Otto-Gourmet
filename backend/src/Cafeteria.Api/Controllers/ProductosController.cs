using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Cafeteria.Api.Data;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/productos")]
public class ProductosController : ControladorBase
{
    public ProductosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Listar(
        int? categoriaId,
        string buscar,
        bool soloDisponibles = false)
    {
        IQueryable<Producto> consulta = Db.Productos.Include(p => p.Categoria);

        if (categoriaId.HasValue)
        {
            consulta = consulta.Where(p => p.CategoriaId == categoriaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            string texto = buscar.Trim().ToLower();

            consulta = consulta.Where(p =>
                p.Nombre.ToLower().Contains(texto) ||
                p.Descripcion.ToLower().Contains(texto));
        }

        if (soloDisponibles)
        {
            consulta = consulta.Where(p => p.Disponible);
        }

        var productos = await consulta
            .OrderBy(p => p.Nombre)
            .Select(p => new
            {
                p.Id,
                p.Codigo,
                p.Nombre,
                p.Descripcion,
                p.Precio,
                p.ImgUrl,
                p.Disponible,
                p.CategoriaId,
                categoria = new
                {
                    p.Categoria.Id,
                    p.Categoria.Nombre
                }
            })
            .ToListAsync();

        return Ok(productos);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Obtener(int id)
    {
        Producto producto = await Db.Productos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto == null)
        {
            return NotFound(new { mensaje = "No existe el producto." });
        }

        return Ok(Respuesta(producto));
    }

    [HttpPost]
    public async Task<IActionResult> Crear(ProductoRequest request)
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
        string descripcion = (request.Descripcion ?? "").Trim();
        string imgUrl = (request.ImgUrl ?? "").Trim();

        if (string.IsNullOrWhiteSpace(imgUrl))
        {
            return BadRequest(new { mensaje = "La URL de la imagen no puede estar vacía." });
        }

        if (nombre.Length < 2)
        {
            return BadRequest(new { mensaje = "El nombre debe tener al menos 2 letras." });
        }

        if (request.Precio < 0)
        {
            return BadRequest(new { mensaje = "El precio no puede ser negativo." });
        }

        Categoria categoria = await Db.Categorias.FindAsync(request.CategoriaId);

        if (categoria == null)
        {
            return BadRequest(new { mensaje = "La categoría no existe." });
        }

        Producto producto = new Producto
        {
            Codigo = await GenerarCodigoUnico(nombre),
            Nombre = nombre,
            Descripcion = descripcion,
            Precio = request.Precio,
            Disponible = request.Disponible,
            CategoriaId = categoria.Id
        };
        producto.ImgUrl = imgUrl;

        Db.Productos.Add(producto);
        await Db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = producto.Id }, Respuesta(producto, categoria));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(int id, ProductoRequest request)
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

        Producto producto = await Db.Productos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto == null)
        {
            return NotFound(new { mensaje = "No existe el producto." });
        }

        string nombre = (request.Nombre ?? "").Trim();
        string descripcion = (request.Descripcion ?? "").Trim();

        if (nombre.Length < 2)
        {
            return BadRequest(new { mensaje = "El nombre debe tener al menos 2 letras." });
        }

        if (request.Precio < 0)
        {
            return BadRequest(new { mensaje = "El precio no puede ser negativo." });
        }

        Categoria categoria = await Db.Categorias.FindAsync(request.CategoriaId);

        if (categoria == null)
        {
            return BadRequest(new { mensaje = "La categoría no existe." });
        }

        producto.Nombre = nombre;
        producto.Descripcion = descripcion;
        producto.Precio = request.Precio;
        producto.Disponible = request.Disponible;
        producto.CategoriaId = categoria.Id;
        producto.ImgUrl = (request.ImgUrl ?? "").Trim();

        await Db.SaveChangesAsync();

        return Ok(Respuesta(producto, categoria));
    }

    [HttpPatch("{id}/disponibilidad")]
    public async Task<IActionResult> CambiarDisponibilidad(int id, DisponibilidadRequest request)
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

        Producto producto = await Db.Productos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto == null)
        {
            return NotFound(new { mensaje = "No existe el producto." });
        }

        producto.Disponible = request.Disponible;
        await Db.SaveChangesAsync();

        return Ok(Respuesta(producto));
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

        Producto producto = await Db.Productos.FindAsync(id);

        if (producto == null)
        {
            return NotFound(new { mensaje = "No existe el producto." });
        }

        bool tienePedidos = await Db.PedidoItems.AnyAsync(i => i.IdProducto == id);

        if (tienePedidos)
        {
            return Conflict(new
            {
                mensaje = "No puedes borrar el producto porque aparece en pedidos. " +
                          "Márcalo como no disponible."
            });
        }

        Db.Productos.Remove(producto);
        await Db.SaveChangesAsync();

        return Ok(new { mensaje = "Producto eliminado." });
    }

    private static object Respuesta(Producto producto, Categoria categoria = null)
    {
        Categoria datosCategoria = categoria ?? producto.Categoria;

        return new
        {
            producto.Id,
            producto.Codigo,
            producto.Nombre,
            producto.Descripcion,
            producto.Precio,
            producto.ImgUrl,
            producto.Disponible,
            producto.CategoriaId,
            categoria = datosCategoria == null
                ? null
                : new
                {
                    datosCategoria.Id,
                    datosCategoria.Nombre
                }
        };
    }

    private async Task<string> GenerarCodigoUnico(string nombre)
    {
        string baseCodigo = Slugify(nombre).ToUpperInvariant();
        string candidato = baseCodigo;
        int sufijo = 2;

        while (await Db.Productos.AnyAsync(p => p.Codigo == candidato))
        {
            candidato = baseCodigo + "-" + sufijo;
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

        string limpio = Regex.Replace(sinTildes.ToString().ToUpperInvariant(), "[^A-Z0-9]+", "-").Trim('-');

        if (limpio.Length == 0)
        {
            return "PRODUCTO";
        }

        return limpio.Length > 240 ? limpio.Substring(0, 240) : limpio;
    }
}

public class ProductoRequest
{
    public string Nombre { get; set; }
    public string Descripcion { get; set; }
    public decimal Precio { get; set; }
    public bool Disponible { get; set; } = true;
    public string ImgUrl { get; set; }
    public int CategoriaId { get; set; }
}

public class DisponibilidadRequest
{
    public bool Disponible { get; set; }
}
