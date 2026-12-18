using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/roles")]
public class RolesController : ControladorBase
{
    public RolesController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<RolDto>>> Listar()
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

        List<Rol> roles = await Db.Roles
            .AsNoTracking()
            .OrderBy(r => r.Id)
            .ToListAsync();

        return Ok(roles.Select(r => r.ToDto()).ToList());
    }
}
