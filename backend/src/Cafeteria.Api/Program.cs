using System.Threading.RateLimiting;
using Cafeteria.Api.Data;
using Cafeteria.Api.Dtos;
using Cafeteria.Api.Filtros;
using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

string puerto = Environment.GetEnvironmentVariable("PORT");

if (!string.IsNullOrWhiteSpace(puerto))
{
    builder.WebHost.UseUrls("http://0.0.0.0:" + puerto);
}

builder.Services.AddScoped<UsuarioActualFilter>();
builder.Services.AddControllers(options =>
{
    options.Filters.AddService<UsuarioActualFilter>();
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new MensajeDto { Mensaje = "Demasiados intentos de inicio de sesión. Espera un momento." },
            token);
    };
});

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        string mensaje = null;

        foreach (var entrada in context.ModelState)
        {
            foreach (var error in entrada.Value.Errors)
            {
                string texto = error.ErrorMessage;

                bool esErrorTecnico =
                    error.Exception != null ||
                    entrada.Key == "$" ||
                    entrada.Key.StartsWith("$.") ||
                    string.IsNullOrWhiteSpace(texto) ||
                    texto.Contains("JSON", StringComparison.OrdinalIgnoreCase) ||
                    texto.Contains("Path:", StringComparison.OrdinalIgnoreCase) ||
                    texto.Contains("could not be converted", StringComparison.OrdinalIgnoreCase) ||
                    texto.Contains("is not valid", StringComparison.OrdinalIgnoreCase);

                if (esErrorTecnico)
                {
                    string campo = "";

                    if (entrada.Key.StartsWith("$."))
                    {
                        campo = entrada.Key.Substring(2).Trim();
                    }
                    else if (!string.IsNullOrWhiteSpace(entrada.Key) && entrada.Key != "$")
                    {
                        campo = entrada.Key.Trim();
                    }

                    if (campo.Length > 0)
                    {
                        mensaje = "El valor de '" + campo + "' no es válido. Revisa el formato de los datos.";
                    }
                    else
                    {
                        mensaje = "El formato de los datos enviados no es válido. Revisa el JSON y los tipos de cada campo.";
                    }
                }
                else
                {
                    mensaje = texto;
                }

                break;
            }

            if (mensaje != null)
            {
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(mensaje))
        {
            mensaje = "Los datos enviados no son válidos.";
        }

        return new BadRequestObjectResult(new MensajeDto { Mensaje = mensaje });
    };
});

string urlPostgres = Environment.GetEnvironmentVariable("DATABASE_URL");
bool usaPostgres = !string.IsNullOrWhiteSpace(urlPostgres);

if (usaPostgres)
{
    string cadenaPostgres = ConfiguracionBaseDatos.CadenaPostgres(urlPostgres);

    builder.Services.AddDbContext<CafeteriaContext>(options =>
        options.UseNpgsql(cadenaPostgres));
}
else
{
    string rutaBaseDatos = Environment.GetEnvironmentVariable("DB_PATH");

    if (string.IsNullOrWhiteSpace(rutaBaseDatos))
    {
        rutaBaseDatos = Path.Combine(builder.Environment.ContentRootPath, "cafeteria.db");
    }
    else
    {
        string carpeta = Path.GetDirectoryName(rutaBaseDatos);

        if (!string.IsNullOrWhiteSpace(carpeta))
        {
            Directory.CreateDirectory(carpeta);
        }

        if (!File.Exists(rutaBaseDatos))
        {
            string baseIncluida = Path.Combine(builder.Environment.ContentRootPath, "cafeteria.db");

            if (File.Exists(baseIncluida) && !string.Equals(baseIncluida, rutaBaseDatos, StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(baseIncluida, rutaBaseDatos);
            }
        }
    }

    builder.Services.AddDbContext<CafeteriaContext>(options =>
        options.UseSqlite("Data Source=" + rutaBaseDatos));
}

builder.Services.AddSingleton<PasswordHasher<Usuario>>();

string origenesPermitidos = Environment.GetEnvironmentVariable("FRONTEND_ORIGINS");

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendAngular", policy =>
    {
        if (origenesPermitidos == "*")
        {
            policy
                .AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else if (string.IsNullOrWhiteSpace(origenesPermitidos))
        {
            policy
                .SetIsOriginAllowed(origen =>
                {
                    return Uri.TryCreate(origen, UriKind.Absolute, out Uri uri)
                        && (uri.Host == "localhost" || uri.Host == "127.0.0.1");
                })
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
        else
        {
            string[] origenes = origenesPermitidos.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            policy
                .WithOrigins(origenes)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    CafeteriaContext db = scope.ServiceProvider.GetRequiredService<CafeteriaContext>();
    db.Database.EnsureCreated();
    DatosIniciales.Cargar(db);
}

app.UseCors("FrontendAngular");
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.MapGet("/api/estado", () => Results.Ok(new
{
    estado = "ok",
    baseDatos = usaPostgres ? "PostgreSQL" : "SQLite",
    hora = Reloj.Ahora()
}));

if (app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists)
{
    app.MapFallbackToFile("index.html");
}

app.Run();
