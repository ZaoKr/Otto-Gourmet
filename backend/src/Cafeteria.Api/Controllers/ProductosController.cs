using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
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
    public async Task<ActionResult<List<ProductoDto>>> Listar(
        int? categoriaId,
        string buscar,
        bool soloDisponibles = false)
    {
        IQueryable<Producto> consulta = Db.Productos
            .AsNoTracking()
            .Include(p => p.Categoria);

        if (categoriaId.HasValue)
        {
            consulta = consulta.Where(p => p.CategoriaId == categoriaId.Value);
        }

        if (soloDisponibles)
        {
            consulta = consulta.Where(p => p.Disponible);
        }

        List<Producto> productos = await consulta
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            string texto = Normalizar(buscar);

            productos = productos
                .Where(p =>
                    Normalizar(p.Nombre).Contains(texto) ||
                    Normalizar(p.Codigo ?? "").Contains(texto))
                .OrderByDescending(p => Normalizar(p.Nombre).StartsWith(texto))
                .ThenBy(p => p.Nombre)
                .ToList();
        }

        return Ok(productos.Select(p => p.ToDto()).ToList());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductoDto>> Obtener(int id)
    {
        Producto producto = await Db.Productos
            .AsNoTracking()
            .Include(p => p.Categoria)
            .Include(p => p.RecetaIngredientes)
                .ThenInclude(r => r.Insumo)
                    .ThenInclude(i => i.UnidadMedida)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (producto == null)
        {
            return NoEncontrado("No existe el producto.");
        }

        return Ok(producto.ToDto(true));
    }

    [HttpPost]
    public async Task<ActionResult<ProductoDto>> Crear(ProductoRequest request)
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
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos del producto." });
        }

        string nombre = (request.Nombre ?? "").Trim();
        string descripcion = (request.Descripcion ?? "").Trim();
        string imgUrl = (request.ImgUrl ?? "").Trim();
        string codigo = (request.Codigo ?? "").Trim();

        if (nombre.Length < 2 || nombre.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El nombre debe tener entre 2 y 255 letras." });
        }

        if (descripcion.Length > 255 || imgUrl.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "La descripción o la imagen son demasiado largas." });
        }

        if (request.Precio <= 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El precio debe ser mayor a cero." });
        }

        Categoria categoria = await Db.Categorias.FindAsync(request.CategoriaId);

        if (categoria == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "La categoría no existe." });
        }

        if (codigo.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El código es demasiado largo." });
        }

        if (codigo.Length > 0)
        {
            bool codigoExiste = await Db.Productos.AnyAsync(p => p.Codigo == codigo);

            if (codigoExiste)
            {
                return Conflict(new MensajeDto { Mensaje = "Ya existe un producto con ese código." });
            }
        }
        else
        {
            codigo = await GenerarCodigoUnico();
        }

        Producto producto = new Producto
        {
            Codigo = codigo,
            Nombre = nombre,
            Descripcion = descripcion,
            Precio = request.Precio,
            ImgUrl = imgUrl,
            Disponible = request.Disponible,
            CategoriaId = categoria.Id,
            Categoria = categoria
        };

        Db.Productos.Add(producto);
        await Db.SaveChangesAsync();

        return CreatedAtAction(nameof(Obtener), new { id = producto.Id }, producto.ToDto());
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ProductoDto>> Editar(int id, ProductoRequest request)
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
            return NoEncontrado("No existe el producto.");
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los datos del producto." });
        }

        string nombre = (request.Nombre ?? "").Trim();
        string descripcion = (request.Descripcion ?? "").Trim();
        string imgUrl = (request.ImgUrl ?? "").Trim();
        string codigo = (request.Codigo ?? "").Trim();

        if (nombre.Length < 2 || nombre.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "El nombre debe tener entre 2 y 255 letras." });
        }

        if (descripcion.Length > 255 || imgUrl.Length > 255)
        {
            return BadRequest(new MensajeDto { Mensaje = "La descripción o la imagen son demasiado largas." });
        }

        if (request.Precio <= 0)
        {
            return BadRequest(new MensajeDto { Mensaje = "El precio debe ser mayor a cero." });
        }

        Categoria categoria = await Db.Categorias.FindAsync(request.CategoriaId);

        if (categoria == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "La categoría no existe." });
        }

        if (codigo.Length > 0 && codigo != producto.Codigo)
        {
            if (codigo.Length > 255)
            {
                return BadRequest(new MensajeDto { Mensaje = "El código es demasiado largo." });
            }

            bool codigoExiste = await Db.Productos.AnyAsync(p => p.Id != id && p.Codigo == codigo);

            if (codigoExiste)
            {
                return Conflict(new MensajeDto { Mensaje = "Ya existe otro producto con ese código." });
            }

            producto.Codigo = codigo;
        }

        producto.Nombre = nombre;
        producto.Descripcion = descripcion;
        producto.Precio = request.Precio;
        producto.ImgUrl = imgUrl;
        producto.Disponible = request.Disponible;
        producto.CategoriaId = categoria.Id;
        producto.Categoria = categoria;

        await Db.SaveChangesAsync();

        return Ok(producto.ToDto());
    }

    [HttpPatch("{id}/disponibilidad")]
    public async Task<ActionResult<ProductoDto>> CambiarDisponibilidad(int id, DisponibilidadRequest request)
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
            return NoEncontrado("No existe el producto.");
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Falta indicar la disponibilidad." });
        }

        producto.Disponible = request.Disponible;
        await Db.SaveChangesAsync();

        return Ok(producto.ToDto());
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

        Producto producto = await Db.Productos.FindAsync(id);

        if (producto == null)
        {
            return NoEncontrado("No existe el producto.");
        }

        bool tienePedidos = await Db.PedidoItems.AnyAsync(i => i.IdProducto == id);

        if (tienePedidos)
        {
            return Conflict(new MensajeDto { Mensaje = "No puedes borrar el producto porque aparece en pedidos. " +
                          "Márcalo como no disponible."
            });
        }

        Db.Productos.Remove(producto);
        await Db.SaveChangesAsync();

        return Ok(new MensajeDto { Mensaje = "Producto eliminado." });
    }

    [HttpGet("{id}/receta")]
    public async Task<ActionResult<List<RecetaIngredienteDto>>> ObtenerReceta(int id)
    {
        bool existe = await Db.Productos.AnyAsync(p => p.Id == id);

        if (!existe)
        {
            return NoEncontrado("No existe el producto.");
        }

        return Ok(await ListarReceta(id));
    }

    [HttpPut("{id}/receta")]
    public async Task<ActionResult<List<RecetaIngredienteDto>>> ActualizarReceta(int id, List<RecetaIngredienteRequest> request)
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

        bool existe = await Db.Productos.AnyAsync(p => p.Id == id);

        if (!existe)
        {
            return NoEncontrado("No existe el producto.");
        }

        if (request == null)
        {
            return BadRequest(new MensajeDto { Mensaje = "Faltan los ingredientes de la receta." });
        }

        HashSet<int> insumosAgregados = new HashSet<int>();
        List<Receta_Ingrediente> nuevas = new List<Receta_Ingrediente>();

        foreach (RecetaIngredienteRequest item in request)
        {
            if (item.InsumoId <= 0)
            {
                return BadRequest(new MensajeDto { Mensaje = "Uno de los insumos no es válido." });
            }

            if (item.CantidadRequerida <= 0)
            {
                return BadRequest(new MensajeDto { Mensaje = "La cantidad de cada insumo debe ser mayor a cero." });
            }

            if (!insumosAgregados.Add(item.InsumoId))
            {
                return BadRequest(new MensajeDto { Mensaje = "No repitas el mismo insumo en la receta." });
            }

            Insumo insumo = await Db.Insumos.FindAsync(item.InsumoId);

            if (insumo == null)
            {
                return BadRequest(new MensajeDto { Mensaje = "Uno de los insumos no existe." });
            }

            nuevas.Add(new Receta_Ingrediente
            {
                ProductoId = id,
                InsumoId = item.InsumoId,
                Cantidad = Math.Round(item.CantidadRequerida, 3)
            });
        }

        List<Receta_Ingrediente> existentes = await Db.RecetasIngredientes
            .Where(r => r.ProductoId == id)
            .ToListAsync();

        Dictionary<int, Receta_Ingrediente> existentesPorInsumo =
            existentes.ToDictionary(r => r.InsumoId);

        HashSet<int> deseados = nuevas.Select(n => n.InsumoId).ToHashSet();
        List<Receta_Ingrediente> sobrantes = existentesPorInsumo.Values
            .Where(r => !deseados.Contains(r.InsumoId))
            .ToList();

        if (sobrantes.Count > 0)
        {
            Db.RecetasIngredientes.RemoveRange(sobrantes);
        }

        foreach (Receta_Ingrediente nueva in nuevas)
        {
            if (existentesPorInsumo.TryGetValue(nueva.InsumoId, out Receta_Ingrediente existente))
            {
                existente.Cantidad = nueva.Cantidad;
            }
            else
            {
                Db.RecetasIngredientes.Add(nueva);
            }
        }

        await Db.SaveChangesAsync();

        return Ok(await ListarReceta(id));
    }

    [HttpDelete("{id}/receta")]
    public async Task<ActionResult<MensajeDto>> EliminarReceta(int id)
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

        bool existe = await Db.Productos.AnyAsync(p => p.Id == id);

        if (!existe)
        {
            return NoEncontrado("No existe el producto.");
        }

        List<Receta_Ingrediente> receta = await Db.RecetasIngredientes
            .Where(r => r.ProductoId == id)
            .ToListAsync();

        Db.RecetasIngredientes.RemoveRange(receta);
        await Db.SaveChangesAsync();

        return Ok(new MensajeDto { Mensaje = "Receta eliminada." });
    }

    private async Task<List<RecetaIngredienteDto>> ListarReceta(int productoId)
    {
        return await Db.RecetasIngredientes
            .AsNoTracking()
            .Include(r => r.Insumo)
                .ThenInclude(i => i.UnidadMedida)
            .Where(r => r.ProductoId == productoId)
            .OrderBy(r => r.InsumoId)
            .Select(r => new RecetaIngredienteDto
            {
                ProductoId = r.ProductoId,
                InsumoId = r.InsumoId,
                Insumo = r.Insumo.Nombre,
                UnidadMedida = r.Insumo.UnidadMedida.Nombre,
                Abreviatura = r.Insumo.UnidadMedida.Abreviatura,
                CantidadRequerida = r.Cantidad
            })
            .ToListAsync();
    }

    private async Task<string> GenerarCodigoUnico()
    {
        while (true)
        {
            string candidato = "PRD-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();

            if (!await Db.Productos.AnyAsync(p => p.Codigo == candidato))
            {
                return candidato;
            }
        }
    }

    private static string Normalizar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return "";
        }

        string normalizado = texto.Trim().Normalize(NormalizationForm.FormD);
        StringBuilder resultado = new StringBuilder();

        foreach (char c in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                resultado.Append(char.ToLowerInvariant(c));
            }
        }

        return resultado.ToString();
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
            return "PRODUCTO";
        }

        return limpio.Length > 240 ? limpio.Substring(0, 240) : limpio;
    }
}
