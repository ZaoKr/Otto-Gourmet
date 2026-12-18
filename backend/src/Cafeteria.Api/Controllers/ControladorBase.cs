using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Filtros;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc;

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
        if (HttpContext?.Items.TryGetValue(UsuarioActualFilter.Clave, out object valor) == true)
        {
            return valor as Usuario;
        }

        return null;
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
        return TieneRol(usuario, "admin", "mesero", "cajero");
    }

    protected static bool EsPersonal(Usuario usuario)
    {
        return EsEmpleado(usuario);
    }

    protected static string RolDe(Usuario usuario)
    {
        return Mapeos.RolDe(usuario);
    }

    protected ActionResult ErrorNoAutorizado()
    {
        return StatusCode(401, new MensajeDto { Mensaje = "Debes iniciar sesión." });
    }

    protected ActionResult ErrorSoloAdmin()
    {
        return StatusCode(403, new MensajeDto { Mensaje = "Solo el administrador puede hacer esto." });
    }

    protected ActionResult ErrorSoloEmpleado()
    {
        return StatusCode(403, new MensajeDto { Mensaje = "Solo el personal del restaurante puede hacer esto." });
    }

    protected ActionResult ErrorProhibido(string mensaje)
    {
        return StatusCode(403, new MensajeDto { Mensaje = mensaje });
    }

    protected ActionResult NoEncontrado(string mensaje)
    {
        return NotFound(new MensajeDto { Mensaje = mensaje });
    }

    protected static bool EsConflictoDeConcurrencia(Exception ex)
    {
        for (Exception actual = ex; actual != null; actual = actual.InnerException)
        {
            if (actual is Npgsql.PostgresException pg &&
                (pg.SqlState == "40001" || pg.SqlState == "40P01"))
            {
                return true;
            }

            if (actual is Microsoft.Data.Sqlite.SqliteException sqlite &&
                (sqlite.SqliteErrorCode == 5 || sqlite.SqliteErrorCode == 6))
            {
                return true;
            }
        }

        return false;
    }
}
