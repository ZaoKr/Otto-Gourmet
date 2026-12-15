using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Cafeteria.Api.Data;

public static class DatosIniciales
{
    public static void Cargar(CafeteriaContext db)
    {
        if (db.Usuarios.Any())
        {
            return;
        }

        PasswordHasher<Usuario> hasher = new PasswordHasher<Usuario>();

        db.Generos.AddRange(
            new Genero { Nombre = "Masculino" },
            new Genero { Nombre = "Femenino" },
            new Genero { Nombre = "Otro" }
        );

        List<Rol> roles = new List<Rol>
        {
            new Rol { Nombre = "admin", Descripcion = "Administrador del sistema" },
            new Rol { Nombre = "mesero", Descripcion = "Atención de mesas y pedidos" },
            new Rol { Nombre = "cajero", Descripcion = "Gestión de caja y pagos" }
        };

        db.Roles.AddRange(roles);

        db.EstadosPedido.AddRange(
            new EstadoPedido { Nombre = "Pendiente", Descripcion = "Pedido recibido" },
            new EstadoPedido { Nombre = "EnPreparacion", Descripcion = "Pedido en preparación" },
            new EstadoPedido { Nombre = "Listo", Descripcion = "Pedido listo para entregar" },
            new EstadoPedido { Nombre = "Entregado", Descripcion = "Pedido entregado al cliente" },
            new EstadoPedido { Nombre = "Cancelado", Descripcion = "Pedido cancelado" }
        );

        db.MetodosPago.AddRange(
            new MetodoPago { Nombre = "Efectivo", Descripcion = "Pago en efectivo" },
            new MetodoPago { Nombre = "Tarjeta", Descripcion = "Pago con tarjeta" }
        );

        Unidad_Medida unidad = new Unidad_Medida { Nombre = "Unidad", Abreviatura = "und" };
        Unidad_Medida gramo = new Unidad_Medida { Nombre = "Gramo", Abreviatura = "g" };
        Unidad_Medida mililitro = new Unidad_Medida { Nombre = "Mililitro", Abreviatura = "ml" };

        db.UnidadesMedida.AddRange(unidad, gramo, mililitro);

        db.Mesas.AddRange(
            new Mesa { NumeroMesa = 1, Capacidad = 4 },
            new Mesa { NumeroMesa = 2, Capacidad = 4 },
            new Mesa { NumeroMesa = 3, Capacidad = 4 },
            new Mesa { NumeroMesa = 4, Capacidad = 6 },
            new Mesa { NumeroMesa = 5, Capacidad = 6 },
            new Mesa { NumeroMesa = 6, Capacidad = 2 }
        );

        db.SaveChanges();

        Rol rolAdmin = roles.First(r => r.Nombre == "admin");

        Usuario admin = new Usuario
        {
            Nombre = "Administrador",
            Apellido = "",
            Email = "admin@cafeteria.com"
        };
        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");

        Usuario cliente = new Usuario
        {
            Nombre = "Cliente de prueba",
            Apellido = "",
            Email = "cliente@cafeteria.com"
        };
        cliente.PasswordHash = hasher.HashPassword(cliente, "Cliente123!");

        db.Usuarios.AddRange(admin, cliente);
        db.SaveChanges();

        db.Empleados.Add(new Empleado
        {
            UsuarioId = admin.Id,
            Activo = true
        });

        db.EmpleadosRoles.Add(new Empleado_Rol
        {
            EmpleadoId = admin.Id,
            RolId = rolAdmin.Id
        });

        db.Clientes.Add(new Cliente
        {
            UsuarioId = cliente.Id
        });

        db.SaveChanges();

        Categoria calientes = new Categoria { Nombre = "Bebidas calientes", Slug = "bebidas-calientes" };
        Categoria frias = new Categoria { Nombre = "Bebidas frías", Slug = "bebidas-frias" };
        Categoria reposteria = new Categoria { Nombre = "Repostería", Slug = "reposteria" };
        Categoria comida = new Categoria { Nombre = "Comida", Slug = "comida" };

        db.Categorias.AddRange(calientes, frias, reposteria, comida);
        db.SaveChanges();

        db.Productos.AddRange(
            new Producto
            {
                Codigo = "CAFE-AMERICANO",
                Nombre = "Café americano",
                Descripcion = "Café negro recién pasado.",
                Precio = 6.00m,
                CategoriaId = calientes.Id,
                ImgUrl = "https://www.nescafe.com/es/sites/default/files/2023-09/1_desk.jpg"
            },
            new Producto
            {
                Codigo = "CAPPUCCINO",
                Nombre = "Cappuccino",
                Descripcion = "Espresso con leche vaporizada y espuma.",
                Precio = 9.50m,
                CategoriaId = calientes.Id
            },
            new Producto
            {
                Codigo = "LATTE",
                Nombre = "Latte",
                Descripcion = "Espresso con leche cremosa.",
                Precio = 9.00m,
                CategoriaId = calientes.Id
            },
            new Producto
            {
                Codigo = "CHOCOLATE-CALIENTE",
                Nombre = "Chocolate caliente",
                Descripcion = "Chocolate con leche y un toque de canela.",
                Precio = 8.00m,
                CategoriaId = calientes.Id
            },
            new Producto
            {
                Codigo = "TE-VERDE",
                Nombre = "Té verde",
                Descripcion = "Té verde natural en hebras.",
                Precio = 5.00m,
                CategoriaId = calientes.Id
            },
            new Producto
            {
                Codigo = "COLD-BREW",
                Nombre = "Cold brew",
                Descripcion = "Café frío preparado lentamente.",
                Precio = 10.00m,
                CategoriaId = frias.Id
            },
            new Producto
            {
                Codigo = "FRAPPE-DE-CAFE",
                Nombre = "Frappé de café",
                Descripcion = "Café frío con hielo y crema.",
                Precio = 12.50m,
                CategoriaId = frias.Id
            },
            new Producto
            {
                Codigo = "LIMONADA-FROZEN",
                Nombre = "Limonada frozen",
                Descripcion = "Limón, hielo y un poco de azúcar.",
                Precio = 9.00m,
                CategoriaId = frias.Id
            },
            new Producto
            {
                Codigo = "JUGO-DE-NARANJA",
                Nombre = "Jugo de naranja",
                Descripcion = "Jugo natural de naranja.",
                Precio = 8.00m,
                CategoriaId = frias.Id
            },
            new Producto
            {
                Codigo = "CROISSANT",
                Nombre = "Croissant",
                Descripcion = "Croissant de mantequilla.",
                Precio = 6.50m,
                CategoriaId = reposteria.Id
            },
            new Producto
            {
                Codigo = "CHEESECAKE",
                Nombre = "Cheesecake",
                Descripcion = "Porción de cheesecake con frutos rojos.",
                Precio = 11.00m,
                CategoriaId = reposteria.Id
            },
            new Producto
            {
                Codigo = "MUFFIN-DE-ARANDANOS",
                Nombre = "Muffin de arándanos",
                Descripcion = "Muffin esponjoso con arándanos.",
                Precio = 7.50m,
                CategoriaId = reposteria.Id
            },
            new Producto
            {
                Codigo = "BROWNIE",
                Nombre = "Brownie",
                Descripcion = "Brownie de chocolate con nueces.",
                Precio = 6.00m,
                CategoriaId = reposteria.Id
            },
            new Producto
            {
                Codigo = "SANDWICH-DE-POLLO",
                Nombre = "Sándwich de pollo",
                Descripcion = "Pan ciabatta con pollo y vegetales.",
                Precio = 13.00m,
                CategoriaId = comida.Id
            },
            new Producto
            {
                Codigo = "EMPANADA-DE-CARNE",
                Nombre = "Empanada de carne",
                Descripcion = "Empanada horneada de carne.",
                Precio = 7.00m,
                CategoriaId = comida.Id
            },
            new Producto
            {
                Codigo = "ENSALADA-CESAR",
                Nombre = "Ensalada César",
                Descripcion = "Lechuga, pollo, queso y aderezo César.",
                Precio = 14.00m,
                CategoriaId = comida.Id
            }
        );

        db.SaveChanges();
    }
}
