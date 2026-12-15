using Cafeteria.Api.Data;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[ApiController]
public abstract class ControladorBase : ControllerBase
{
    protected readonly CafeteriaContext Db;

    protected ControladorBase(CafeteriaContext db)
    {
        Db = db;
    }

    protected Usuario UsuarioActual()
    {
        string autorizacion = Request.Headers.Authorization.ToString();

        if (!autorizacion.StartsWith("Bearer "))
        {
            return null;
        }

        string token = autorizacion.Substring("Bearer ".Length).Trim();

        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        DateTime ahora = Reloj.Ahora();

        Sesion sesion = Db.Sesiones
            .Include(s => s.Usuario)
                .ThenInclude(u => u.Cliente)
            .Include(s => s.Usuario)
                .ThenInclude(u => u.Empleado)
                    .ThenInclude(e => e.EmpleadoRoles)
                        .ThenInclude(er => er.Rol)
            .FirstOrDefault(s => s.Token == token && s.FechaExpiracion > ahora);

        return sesion?.Usuario;
    }

    protected static bool TieneRol(Usuario usuario, params string[] roles)
    {
        if (usuario?.Empleado == null || !usuario.Empleado.Estado)
        {
            return false;
        }

        if (usuario.Empleado.EmpleadoRoles == null)
        {
            return false;
        }

        return usuario.Empleado.EmpleadoRoles.Any(er =>
            er.Rol != null &&
            er.Rol.Estado &&
            roles.Any(rol => string.Equals(er.Rol.Nombre, rol, StringComparison.OrdinalIgnoreCase)));
    }

    protected static bool EsAdmin(Usuario usuario)
    {
        return TieneRol(usuario, "admin");
    }

    protected static bool EsEmpleado(Usuario usuario)
    {
        return usuario?.Empleado != null && usuario.Empleado.Estado;
    }

    protected static bool EsPersonal(Usuario usuario)
    {
        return EsAdmin(usuario) || EsEmpleado(usuario);
    }

    protected static string RolDe(Usuario usuario)
    {
        if (EsAdmin(usuario))
        {
            return "admin";
        }

        if (EsEmpleado(usuario))
        {
            return "empleado";
        }

        return "cliente";
    }

    protected IActionResult ErrorNoAutorizado()
    {
        return StatusCode(401, new { mensaje = "Debes iniciar sesión." });
    }

    protected IActionResult ErrorSoloAdmin()
    {
        return StatusCode(403, new { mensaje = "Solo el administrador puede hacer esto." });
    }

    protected IActionResult ErrorSoloEmpleado()
    {
        return StatusCode(403, new { mensaje = "Solo el personal del restaurante puede hacer esto." });
    }

    protected IActionResult ErrorProhibido(string mensaje)
    {
        return StatusCode(403, new { mensaje });
    }

    protected IActionResult NoEncontrado(string mensaje)
    {
        return NotFound(new { mensaje });
    }
}
