using Cafeteria.Api.Data;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Filtros;

public sealed class UsuarioActualFilter : IAsyncActionFilter
{
    public const string Clave = "Cafeteria.UsuarioActual";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        CafeteriaContext db = context.HttpContext.RequestServices.GetRequiredService<CafeteriaContext>();
        string autorizacion = context.HttpContext.Request.Headers.Authorization.ToString();
        Usuario usuario = null;

        if (autorizacion.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            string token = autorizacion.Substring("Bearer ".Length).Trim();

            if (!string.IsNullOrWhiteSpace(token))
            {
                DateTime ahora = Reloj.Ahora();

                Sesion sesion = await db.Sesiones
                    .AsNoTracking()
                    .Include(s => s.Usuario)
                        .ThenInclude(u => u.Cliente)
                    .Include(s => s.Usuario)
                        .ThenInclude(u => u.Empleado)
                            .ThenInclude(e => e.EmpleadoRoles)
                                .ThenInclude(er => er.Rol)
                    .FirstOrDefaultAsync(s => s.Token == token && s.FechaExpiracion > ahora);

                usuario = sesion?.Usuario;
            }
        }

        context.HttpContext.Items[Clave] = usuario;

        await next();
    }
}
