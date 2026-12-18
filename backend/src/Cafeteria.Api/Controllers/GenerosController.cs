using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/generos")]
public class GenerosController : ControladorBase
{
    public GenerosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<GeneroDto>>> Listar()
    {
        List<Genero> generos = await Db.Generos
            .AsNoTracking()
            .OrderBy(g => g.Id)
            .ToListAsync();

        return Ok(generos.Select(g => g.ToDto()).ToList());
    }
}
