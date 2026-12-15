using Cafeteria.Api.Data;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Controllers;

[Route("api/auth")]
public class AuthController : ControladorBase
{
    private readonly PasswordHasher<Usuario> hasher;

    public AuthController(CafeteriaContext db, PasswordHasher<Usuario> hasher) : base(db)
    {
        this.hasher = hasher;
    }

    [HttpPost("registro")]
    public async Task<IActionResult> Registro(RegistroRequest request)
    {
        string nombre = (request.Nombre ?? "").Trim();
        string email = (request.Email ?? "").Trim().ToLower();
        string password = request.Password ?? "";

        if (nombre.Length < 2)
        {
            return BadRequest(new { mensaje = "Escribe tu nombre." });
        }

        if (!email.Contains("@") || !email.Contains("."))
        {
            return BadRequest(new { mensaje = "Escribe un correo válido." });
        }

        if (password.Length < 6)
        {
            return BadRequest(new { mensaje = "La contraseña debe tener al menos 6 caracteres." });
        }

        bool existe = await Db.Usuarios.AnyAsync(u => u.Correo == email);

        if (existe)
        {
            return Conflict(new { mensaje = "Ya existe una cuenta con ese correo." });
        }

        DateTime ahora = Reloj.Ahora();

        Usuario usuario = new Usuario
        {
            Nombre = nombre,
            Apellido = "",
            Correo = email,
            PasswordHash = ""
        };

        usuario.PasswordHash = hasher.HashPassword(usuario, password);

        Db.Usuarios.Add(usuario);
        await Db.SaveChangesAsync();

        Db.Clientes.Add(new Cliente { UsuarioId = usuario.Id });

        Sesion sesion = CrearSesion(usuario, ahora);
        Db.Sesiones.Add(sesion);
        await Db.SaveChangesAsync();

        return Ok(new
        {
            token = sesion.Token,
            usuario = new
            {
                usuario.Id,
                usuario.Nombre,
                email = usuario.Correo,
                rol = "cliente"
            }
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        string email = (request.Email ?? "").Trim().ToLower();
        string password = request.Password ?? "";

        Usuario usuario = await Db.Usuarios
            .Include(u => u.Cliente)
            .Include(u => u.Empleado)
                .ThenInclude(e => e.EmpleadoRoles)
                    .ThenInclude(er => er.Rol)
            .FirstOrDefaultAsync(u => u.Correo == email);

        if (usuario == null)
        {
            return Unauthorized(new { mensaje = "Correo o contraseña incorrectos." });
        }

        PasswordVerificationResult resultado =
            hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password);

        if (resultado == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { mensaje = "Correo o contraseña incorrectos." });
        }

        DateTime ahora = Reloj.Ahora();

        List<Sesion> vencidas = await Db.Sesiones
            .Where(s => s.FechaExpiracion <= ahora)
            .ToListAsync();

        Db.Sesiones.RemoveRange(vencidas);

        Sesion sesion = CrearSesion(usuario, ahora);
        Db.Sesiones.Add(sesion);
        await Db.SaveChangesAsync();

        return Ok(new
        {
            token = sesion.Token,
            usuario = new
            {
                usuario.Id,
                usuario.Nombre,
                email = usuario.Correo,
                rol = RolDe(usuario)
            }
        });
    }

    [HttpGet("yo")]
    public IActionResult Yo()
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        return Ok(new
        {
            usuario.Id,
            usuario.Nombre,
            email = usuario.Correo,
            rol = RolDe(usuario)
        });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        string autorizacion = Request.Headers.Authorization.ToString();

        if (!autorizacion.StartsWith("Bearer "))
        {
            return Ok(new { mensaje = "Sesión cerrada." });
        }

        string token = autorizacion.Substring("Bearer ".Length).Trim();

        Sesion sesion = await Db.Sesiones.FirstOrDefaultAsync(s => s.Token == token);

        if (sesion != null)
        {
            Db.Sesiones.Remove(sesion);
            await Db.SaveChangesAsync();
        }

        return Ok(new { mensaje = "Sesión cerrada." });
    }

    private static Sesion CrearSesion(Usuario usuario, DateTime ahora)
    {
        return new Sesion
        {
            Token = Guid.NewGuid().ToString("N"),
            UsuarioId = usuario.Id,
            FechaCreacion = ahora,
            FechaExpiracion = ahora.AddDays(7)
        };
    }
}

public class RegistroRequest
{
    public string Nombre { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; }
    public string Password { get; set; }
}
