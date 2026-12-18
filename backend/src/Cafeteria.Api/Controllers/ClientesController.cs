using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/clientes")]
public class ClientesController : ControladorBase
{
    public ClientesController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<ClienteDto>>> Listar()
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

        List<Cliente> clientes = await Db.Clientes
            .AsNoTracking()
            .Include(c => c.Usuario)
            .Include(c => c.DatosFiscales)
            .OrderBy(c => c.UsuarioId)
            .ToListAsync();

        return Ok(clientes.Select(c => c.ToDto()).ToList());
    }
}
