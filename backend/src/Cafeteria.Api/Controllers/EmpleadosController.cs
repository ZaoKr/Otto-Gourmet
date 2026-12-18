using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/empleados")]
public class EmpleadosController : ControladorBase
{
    public EmpleadosController(CafeteriaContext db) : base(db)
    {
    }

    [HttpGet]
    public async Task<ActionResult<List<EmpleadoDto>>> Listar()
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

        List<Empleado> empleados = await Db.Empleados
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.EmpleadoRoles)
                .ThenInclude(er => er.Rol)
            .OrderBy(e => e.UsuarioId)
            .ToListAsync();

        return Ok(empleados.Select(e => e.ToDto()).ToList());
    }

    [HttpPut("{usuarioId}/roles")]
    public async Task<ActionResult<EmpleadoDto>> ActualizarRoles(int usuarioId, EmpleadoRolesRequest request)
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
            return BadRequest(new MensajeDto { Mensaje = "Faltan los roles del empleado." });
        }

        Empleado empleado = await Db.Empleados
            .Include(e => e.User)
            .Include(e => e.EmpleadoRoles)
                .ThenInclude(er => er.Rol)
            .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId);

        if (empleado == null)
        {
            return NoEncontrado("No existe el empleado.");
        }

        List<int> rolIds = (request.RolIds ?? new List<int>())
            .Distinct()
            .ToList();

        if (rolIds.Any(id => id <= 0))
        {
            return BadRequest(new MensajeDto { Mensaje = "Uno de los roles no existe." });
        }

        List<Rol> roles = await Db.Roles
            .Where(r => rolIds.Contains(r.Id))
            .OrderBy(r => r.Id)
            .ToListAsync();

        if (roles.Count != rolIds.Count)
        {
            return BadRequest(new MensajeDto { Mensaje = "Uno de los roles no existe." });
        }

        HashSet<int> rolesDeseados = roles.Select(r => r.Id).ToHashSet();

        List<Empleado_Rol> actuales = await Db.EmpleadosRoles
            .Where(er => er.EmpleadoId == usuarioId)
            .ToListAsync();

        HashSet<int> rolesActuales = actuales.Select(er => er.RolId).ToHashSet();

        List<Empleado_Rol> sobrantes = actuales
            .Where(er => !rolesDeseados.Contains(er.RolId))
            .ToList();

        if (sobrantes.Count > 0)
        {
            Db.EmpleadosRoles.RemoveRange(sobrantes);
        }

        foreach (Rol rol in roles)
        {
            if (!rolesActuales.Contains(rol.Id))
            {
                Db.EmpleadosRoles.Add(new Empleado_Rol
                {
                    EmpleadoId = usuarioId,
                    RolId = rol.Id
                });
            }
        }

        await Db.SaveChangesAsync();

        Empleado actualizado = await Db.Empleados
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.EmpleadoRoles)
                .ThenInclude(er => er.Rol)
            .FirstAsync(e => e.UsuarioId == usuarioId);

        return Ok(actualizado.ToDto());
    }
}
