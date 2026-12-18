using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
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
        if (request == null)
        {
            return BadRequest(new { mensaje = "Faltan los datos de registro." });
        }

        string nombre = (request.Nombre ?? "").Trim();
        string apellido = (request.Apellido ?? "").Trim();
        string email = (request.Email ?? "").Trim().ToLowerInvariant();
        string password = request.Password ?? "";

        if (nombre.Length < 2)
        {
            return BadRequest(new { mensaje = "Escribe tu nombre." });
        }

        if (nombre.Length > 255 || apellido.Length > 255)
        {
            return BadRequest(new { mensaje = "El nombre o el apellido son demasiado largos." });
        }

        if (!email.Contains("@") || !email.Contains(".") || email.Length > 255)
        {
            return BadRequest(new { mensaje = "Escribe un correo válido." });
        }

        if (password.Length < 6)
        {
            return BadRequest(new { mensaje = "La contraseña debe tener al menos 6 caracteres." });
        }

        if (request.GeneroId.HasValue)
        {
            bool generoExiste = await Db.Generos.AnyAsync(g => g.Id == request.GeneroId.Value);

            if (!generoExiste)
            {
                return BadRequest(new { mensaje = "El género seleccionado no existe." });
            }
        }

        bool existe = await Db.Usuarios.AnyAsync(u => u.Correo == email);

        if (existe)
        {
            return Conflict(new { mensaje = "Ya existe una cuenta con ese correo." });
        }

        Usuario usuario = new Usuario
        {
            Nombre = nombre,
            Apellido = apellido,
            Correo = email,
            GeneroId = request.GeneroId
        };

        usuario.PasswordHash = hasher.HashPassword(usuario, password);

        Db.Usuarios.Add(usuario);
        await Db.SaveChangesAsync();

        Cliente cliente = new Cliente { UsuarioId = usuario.Id };
        usuario.Cliente = cliente;
        Db.Clientes.Add(cliente);

        DateTime ahora = Reloj.Ahora();
        Sesion sesion = CrearSesion(usuario, ahora);
        Db.Sesiones.Add(sesion);
        await Db.SaveChangesAsync();

        return Ok(sesion.ToDto(usuario));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (request == null)
        {
            return BadRequest(new { mensaje = "Faltan los datos de inicio de sesión." });
        }

        string email = (request.Email ?? "").Trim().ToLowerInvariant();
        string password = request.Password ?? "";

        Usuario usuario = await Db.Usuarios
            .Include(u => u.Cliente)
            .Include(u => u.Empleado)
                .ThenInclude(e => e.EmpleadoRoles)
                    .ThenInclude(er => er.Rol)
            .FirstOrDefaultAsync(u => u.Correo == email);

        if (usuario == null || string.IsNullOrWhiteSpace(usuario.PasswordHash))
        {
            return Unauthorized(new { mensaje = "Correo o contraseña incorrectos." });
        }

        PasswordVerificationResult resultado =
            hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password);

        if (resultado == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { mensaje = "Correo o contraseña incorrectos." });
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, password);
        }

        DateTime ahora = Reloj.Ahora();

        List<Sesion> vencidas = await Db.Sesiones
            .Where(s => s.FechaExpiracion <= ahora)
            .ToListAsync();

        if (vencidas.Count > 0)
        {
            Db.Sesiones.RemoveRange(vencidas);
        }

        Sesion sesion = CrearSesion(usuario, ahora);
        Db.Sesiones.Add(sesion);
        await Db.SaveChangesAsync();

        return Ok(sesion.ToDto(usuario));
    }

    [HttpGet("yo")]
    public IActionResult Yo()
    {
        Usuario usuario = UsuarioActual();

        if (usuario == null)
        {
            return ErrorNoAutorizado();
        }

        return Ok(usuario.ToDto());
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
