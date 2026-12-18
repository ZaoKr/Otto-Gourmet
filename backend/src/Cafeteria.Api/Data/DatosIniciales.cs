using Cafeteria.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace Cafeteria.Api.Data;

public static class DatosIniciales
{
    public static void Cargar(CafeteriaContext db)
    {
        PasswordHasher<Usuario> hasher = new PasswordHasher<Usuario>();
        DateTime ahora = Reloj.Ahora();

        AsegurarGeneros(db);
        AsegurarRoles(db);
        AsegurarEstadosPedido(db);
        AsegurarMetodosPago(db);
        Dictionary<string, Unidad_Medida> unidades = AsegurarUnidades(db);

        Usuario admin = AsegurarUsuario(
            db, hasher, "Administrador", "", "admin@cafeteria.com", "Admin123!", "admin", true);

        AsegurarUsuario(
            db, hasher, "Cliente de prueba", "", "cliente@cafeteria.com", "Cliente123!", null, false);

        AsegurarUsuario(
            db, hasher, "Mesero de prueba", "", "mesero@cafeteria.com", "Mesero123!", "mesero", true);

        AsegurarUsuario(
            db, hasher, "Cajero de prueba", "", "cajero@cafeteria.com", "Cajero123!", "cajero", true);

        AsegurarMesas(db);

        Dictionary<string, Categoria> categorias = AsegurarCategorias(db);
        AsegurarProductos(db, categorias);

        Dictionary<string, Insumo> insumos = AsegurarInsumos(db, unidades, admin, ahora);
        AsegurarRecetas(db, insumos);
    }

    private static void AsegurarGeneros(CafeteriaContext db)
    {
        string[] nombres = { "Masculino", "Femenino", "Otro" };

        foreach (string nombre in nombres)
        {
            if (!db.Generos.Any(g => g.Nombre == nombre))
            {
                db.Generos.Add(new Genero { Nombre = nombre });
            }
        }

        db.SaveChanges();
    }

    private static List<Rol> AsegurarRoles(CafeteriaContext db)
    {
        (string Nombre, string Descripcion)[] definiciones =
        {
            ("admin", "Administrador del sistema"),
            ("mesero", "Atención de mesas y pedidos"),
            ("cajero", "Gestión de caja y pagos")
        };

        foreach ((string nombre, string descripcion) in definiciones)
        {
            Rol rol = db.Roles.FirstOrDefault(r => r.Nombre == nombre);

            if (rol == null)
            {
                rol = new Rol
                {
                    Nombre = nombre,
                    Descripcion = descripcion,
                    Estado = true
                };

                db.Roles.Add(rol);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(rol.Descripcion))
                {
                    rol.Descripcion = descripcion;
                }

                if (!rol.Estado)
                {
                    rol.Estado = true;
                }
            }
        }

        db.SaveChanges();

        return db.Roles.OrderBy(r => r.Id).ToList();
    }

    private static void AsegurarEstadosPedido(CafeteriaContext db)
    {
        (string Nombre, string Descripcion)[] definiciones =
        {
            ("Pendiente", "Pedido recibido"),
            ("EnPreparacion", "Pedido en preparación"),
            ("Listo", "Pedido listo para entregar"),
            ("Entregado", "Pedido entregado al cliente"),
            ("Pagado", "Pedido pagado"),
            ("Cancelado", "Pedido cancelado")
        };

        foreach ((string nombre, string descripcion) in definiciones)
        {
            EstadoPedido estado = db.EstadosPedido.FirstOrDefault(e => e.Nombre == nombre);

            if (estado == null)
            {
                db.EstadosPedido.Add(new EstadoPedido
                {
                    Nombre = nombre,
                    Descripcion = descripcion
                });
            }
            else if (string.IsNullOrWhiteSpace(estado.Descripcion))
            {
                estado.Descripcion = descripcion;
            }
        }

        db.SaveChanges();
    }

    private static void AsegurarMetodosPago(CafeteriaContext db)
    {
        (string Nombre, string Descripcion)[] definiciones =
        {
            ("Efectivo", "Pago en efectivo"),
            ("Tarjeta", "Pago con tarjeta"),
            ("Transferencia", "Pago por transferencia bancaria")
        };

        foreach ((string nombre, string descripcion) in definiciones)
        {
            MetodoPago metodo = db.MetodosPago.FirstOrDefault(m => m.Nombre == nombre);

            if (metodo == null)
            {
                db.MetodosPago.Add(new MetodoPago
                {
                    Nombre = nombre,
                    Descripcion = descripcion
                });
            }
            else if (string.IsNullOrWhiteSpace(metodo.Descripcion))
            {
                metodo.Descripcion = descripcion;
            }
        }

        db.SaveChanges();
    }

    private static Dictionary<string, Unidad_Medida> AsegurarUnidades(CafeteriaContext db)
    {
        (string Nombre, string Abreviatura)[] definiciones =
        {
            ("Unidad", "und"),
            ("Gramo", "g"),
            ("Kilogramo", "kg"),
            ("Mililitro", "ml"),
            ("Litro", "l")
        };

        Dictionary<string, Unidad_Medida> resultado =
            new Dictionary<string, Unidad_Medida>(StringComparer.OrdinalIgnoreCase);

        foreach ((string nombre, string abreviatura) in definiciones)
        {
            Unidad_Medida unidad = db.UnidadesMedida
                .FirstOrDefault(u => u.Abreviatura == abreviatura || u.Nombre == nombre);

            if (unidad == null)
            {
                unidad = new Unidad_Medida
                {
                    Nombre = nombre,
                    Abreviatura = abreviatura
                };

                db.UnidadesMedida.Add(unidad);
            }

            resultado[abreviatura] = unidad;
        }

        db.SaveChanges();

        return resultado;
    }

    private static Usuario AsegurarUsuario(
        CafeteriaContext db,
        PasswordHasher<Usuario> hasher,
        string nombre,
        string apellido,
        string email,
        string password,
        string rol,
        bool esEmpleado)
    {
        string correo = email.Trim().ToLowerInvariant();
        Usuario usuario = db.Usuarios.FirstOrDefault(u => u.Correo == correo);

        if (usuario == null)
        {
            usuario = new Usuario
            {
                Nombre = nombre,
                Apellido = apellido,
                Correo = correo
            };

            usuario.PasswordHash = hasher.HashPassword(usuario, password);
            db.Usuarios.Add(usuario);
            db.SaveChanges();
        }
        else if (string.IsNullOrWhiteSpace(usuario.PasswordHash))
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, password);
            db.SaveChanges();
        }

        if (esEmpleado)
        {
            Empleado empleado = db.Empleados.FirstOrDefault(e => e.UsuarioId == usuario.Id);

            if (empleado == null)
            {
                db.Empleados.Add(new Empleado
                {
                    UsuarioId = usuario.Id,
                    Estado = true
                });

                db.SaveChanges();
            }
            else if (!empleado.Estado)
            {
                empleado.Estado = true;
                db.SaveChanges();
            }

            if (!string.IsNullOrWhiteSpace(rol))
            {
                Rol rolDb = db.Roles.FirstOrDefault(r => r.Nombre == rol);

                if (rolDb != null)
                {
                    bool tieneRol = db.EmpleadosRoles
                        .Any(er => er.EmpleadoId == usuario.Id && er.RolId == rolDb.Id);

                    if (!tieneRol)
                    {
                        db.EmpleadosRoles.Add(new Empleado_Rol
                        {
                            EmpleadoId = usuario.Id,
                            RolId = rolDb.Id
                        });

                        db.SaveChanges();
                    }
                }
            }
        }
        else
        {
            bool esCliente = db.Clientes.Any(c => c.UsuarioId == usuario.Id);

            if (!esCliente)
            {
                db.Clientes.Add(new Cliente { UsuarioId = usuario.Id });
                db.SaveChanges();
            }
        }

        return usuario;
    }

    private static void AsegurarMesas(CafeteriaContext db)
    {
        (int Numero, int Capacidad)[] definiciones =
        {
            (1, 4),
            (2, 4),
            (3, 4),
            (4, 4),
            (5, 6),
            (6, 6),
            (7, 2),
            (8, 2),
            (9, 8),
            (10, 8)
        };

        foreach ((int numero, int capacidad) in definiciones)
        {
            if (!db.Mesas.Any(m => m.Numero == numero))
            {
                db.Mesas.Add(new Mesa
                {
                    Numero = numero,
                    Capacidad = capacidad,
                    Estado = true
                });
            }
        }

        db.SaveChanges();
    }

    private static Dictionary<string, Categoria> AsegurarCategorias(CafeteriaContext db)
    {
        (string Nombre, string Slug, string Descripcion)[] definiciones =
        {
            ("Bebidas calientes", "bebidas-calientes", "Cafés, tés y chocolate."),
            ("Bebidas frías", "bebidas-frias", "Cafés fríos, jugos y limonadas."),
            ("Repostería", "reposteria", "Postres y panadería."),
            ("Comida", "comida", "Sándwiches, empanadas y ensaladas.")
        };

        Dictionary<string, Categoria> resultado =
            new Dictionary<string, Categoria>(StringComparer.OrdinalIgnoreCase);

        foreach ((string nombre, string slug, string descripcion) in definiciones)
        {
            Categoria categoria = db.Categorias
                .FirstOrDefault(c => c.Slug == slug || c.Nombre == nombre);

            if (categoria == null)
            {
                categoria = new Categoria
                {
                    Nombre = nombre,
                    Slug = slug,
                    Descripcion = descripcion,
                    Estado = true
                };

                db.Categorias.Add(categoria);
            }
            else if (string.IsNullOrWhiteSpace(categoria.Descripcion))
            {
                categoria.Descripcion = descripcion;
            }

            resultado[nombre] = categoria;
        }

        db.SaveChanges();

        return resultado;
    }

    private static void AsegurarProductos(
        CafeteriaContext db,
        Dictionary<string, Categoria> categorias)
    {
        (string Codigo, string Nombre, string Descripcion, decimal Precio, string Categoria, string ImgUrl)[] definiciones =
        {
            ("CAFE-AMERICANO", "Café americano", "Café negro recién pasado.", 6.00m,
                "Bebidas calientes", "https://www.nescafe.com/es/sites/default/files/2023-09/1_desk.jpg"),
            ("CAPPUCCINO", "Cappuccino", "Espresso con leche vaporizada y espuma.", 9.50m,
                "Bebidas calientes", ""),
            ("LATTE", "Latte", "Espresso con leche cremosa.", 9.00m,
                "Bebidas calientes", ""),
            ("CHOCOLATE-CALIENTE", "Chocolate caliente", "Chocolate con leche y un toque de canela.", 8.00m,
                "Bebidas calientes", ""),
            ("TE-VERDE", "Té verde", "Té verde natural en hebras.", 5.00m,
                "Bebidas calientes", ""),
            ("COLD-BREW", "Cold brew", "Café frío preparado lentamente.", 10.00m,
                "Bebidas frías", ""),
            ("FRAPPE-DE-CAFE", "Frappé de café", "Café frío con hielo y crema.", 12.50m,
                "Bebidas frías", ""),
            ("LIMONADA-FROZEN", "Limonada frozen", "Limón, hielo y un poco de azúcar.", 9.00m,
                "Bebidas frías", ""),
            ("JUGO-DE-NARANJA", "Jugo de naranja", "Jugo natural de naranja.", 8.00m,
                "Bebidas frías", ""),
            ("CROISSANT", "Croissant", "Croissant de mantequilla.", 6.50m,
                "Repostería", ""),
            ("CHEESECAKE", "Cheesecake", "Porción de cheesecake con frutos rojos.", 11.00m,
                "Repostería", ""),
            ("MUFFIN-DE-ARANDANOS", "Muffin de arándanos", "Muffin esponjoso con arándanos.", 7.50m,
                "Repostería", ""),
            ("BROWNIE", "Brownie", "Brownie de chocolate con nueces.", 6.00m,
                "Repostería", ""),
            ("SANDWICH-DE-POLLO", "Sándwich de pollo", "Pan ciabatta con pollo y vegetales.", 13.00m,
                "Comida", ""),
            ("EMPANADA-DE-CARNE", "Empanada de carne", "Empanada horneada de carne.", 7.00m,
                "Comida", ""),
            ("ENSALADA-CESAR", "Ensalada César", "Lechuga, pollo, queso y aderezo César.", 14.00m,
                "Comida", "")
        };

        foreach ((string codigo, string nombre, string descripcion, decimal precio, string nombreCategoria, string imgUrl) in definiciones)
        {
            bool existe = db.Productos.Any(p => p.Codigo == codigo || p.Nombre == nombre);

            if (existe)
            {
                continue;
            }

            if (!categorias.TryGetValue(nombreCategoria, out Categoria categoria))
            {
                continue;
            }

            db.Productos.Add(new Producto
            {
                Codigo = codigo,
                Nombre = nombre,
                Descripcion = descripcion,
                Precio = precio,
                ImgUrl = imgUrl,
                Disponible = true,
                CategoriaId = categoria.Id
            });
        }

        db.SaveChanges();
    }

    private static Dictionary<string, Insumo> AsegurarInsumos(
        CafeteriaContext db,
        Dictionary<string, Unidad_Medida> unidades,
        Usuario admin,
        DateTime ahora)
    {
        (string Codigo, string Nombre, string Unidad, decimal StockMinimo, decimal StockInicial)[] definiciones =
        {
            ("CAFE-GRANO", "Café en grano", "g", 500m, 5000m),
            ("LECHE", "Leche", "ml", 1000m, 10000m),
            ("AZUCAR", "Azúcar", "g", 500m, 3000m),
            ("HARINA", "Harina", "g", 500m, 4000m),
            ("HUEVOS", "Huevos", "und", 12m, 60m),
            ("AGUA", "Agua", "ml", 2000m, 20000m),
            ("CHOCOLATE", "Chocolate", "g", 300m, 2000m),
            ("TE-VERDE-INSUMO", "Té verde", "g", 100m, 500m),
            ("LIMON", "Limón", "und", 10m, 50m),
            ("NARANJA", "Naranja", "und", 10m, 50m),
            ("MANTEQUILLA", "Mantequilla", "g", 200m, 1000m),
            ("QUESO", "Queso crema", "g", 200m, 1000m),
            ("POLLO", "Pollo", "g", 500m, 3000m),
            ("PAN", "Pan ciabatta", "und", 10m, 40m),
            ("LECHUGA", "Lechuga", "und", 5m, 20m),
            ("CARNE", "Carne molida", "g", 500m, 2000m),
            ("ARANDANOS", "Arándanos", "g", 200m, 1000m),
            ("NUECES", "Nueces", "g", 200m, 1000m),
            ("CREMA", "Crema", "ml", 500m, 2000m)
        };

        Dictionary<string, Insumo> resultado =
            new Dictionary<string, Insumo>(StringComparer.OrdinalIgnoreCase);

        foreach ((string codigo, string nombre, string abreviatura, decimal stockMinimo, decimal stockInicial) in definiciones)
        {
            if (!unidades.TryGetValue(abreviatura, out Unidad_Medida unidad))
            {
                continue;
            }

            Insumo insumo = db.Insumos
                .FirstOrDefault(i => i.Codigo == codigo || i.Nombre == nombre);

            if (insumo == null)
            {
                insumo = new Insumo
                {
                    Codigo = codigo,
                    Nombre = nombre,
                    Stock = stockInicial,
                    StockMinimo = stockMinimo,
                    UnidadMedidaId = unidad.Id,
                    Estado = true
                };

                db.Insumos.Add(insumo);
                db.SaveChanges();
            }
            else if (!insumo.Estado)
            {
                insumo.Estado = true;
                db.SaveChanges();
            }

            bool tieneMovimientos = db.MovimientosInventario.Any(m => m.InsumoId == insumo.Id);

            if (!tieneMovimientos)
            {
                db.MovimientosInventario.Add(new MovimientoInventario
                {
                    InsumoId = insumo.Id,
                    UsuarioId = admin.Id,
                    TipoMovimiento = "Entrada",
                    Cantidad = stockInicial,
                    Fecha = ahora,
                    Descripcion = "Stock inicial"
                });

                db.SaveChanges();
            }

            List<MovimientoInventario> movimientos = db.MovimientosInventario
                .Where(m => m.InsumoId == insumo.Id)
                .ToList();

            decimal stockActual = movimientos.Sum(m =>
                m.TipoMovimiento == "Salida" ? -m.Cantidad : m.Cantidad);

            if (insumo.Stock != stockActual)
            {
                insumo.Stock = stockActual;
                db.SaveChanges();
            }

            resultado[codigo] = insumo;
        }

        return resultado;
    }

    private static void AsegurarRecetas(
        CafeteriaContext db,
        Dictionary<string, Insumo> insumos)
    {
        (string Producto, string Insumo, decimal Cantidad)[] recetas =
        {
            ("CAFE-AMERICANO", "CAFE-GRANO", 15m),
            ("CAFE-AMERICANO", "AGUA", 200m),
            ("CAPPUCCINO", "CAFE-GRANO", 18m),
            ("CAPPUCCINO", "LECHE", 150m),
            ("LATTE", "CAFE-GRANO", 18m),
            ("LATTE", "LECHE", 200m),
            ("CHOCOLATE-CALIENTE", "CHOCOLATE", 30m),
            ("CHOCOLATE-CALIENTE", "LECHE", 200m),
            ("TE-VERDE", "TE-VERDE-INSUMO", 5m),
            ("TE-VERDE", "AGUA", 250m),
            ("COLD-BREW", "CAFE-GRANO", 20m),
            ("COLD-BREW", "AGUA", 250m),
            ("FRAPPE-DE-CAFE", "CAFE-GRANO", 18m),
            ("FRAPPE-DE-CAFE", "LECHE", 150m),
            ("FRAPPE-DE-CAFE", "AZUCAR", 10m),
            ("LIMONADA-FROZEN", "LIMON", 2m),
            ("LIMONADA-FROZEN", "AZUCAR", 20m),
            ("LIMONADA-FROZEN", "AGUA", 250m),
            ("JUGO-DE-NARANJA", "NARANJA", 4m),
            ("CROISSANT", "HARINA", 100m),
            ("CROISSANT", "MANTEQUILLA", 30m),
            ("CHEESECAKE", "HARINA", 80m),
            ("CHEESECAKE", "MANTEQUILLA", 30m),
            ("CHEESECAKE", "CREMA", 100m),
            ("CHEESECAKE", "ARANDANOS", 30m),
            ("MUFFIN-DE-ARANDANOS", "HARINA", 90m),
            ("MUFFIN-DE-ARANDANOS", "HUEVOS", 1m),
            ("MUFFIN-DE-ARANDANOS", "ARANDANOS", 30m),
            ("MUFFIN-DE-ARANDANOS", "AZUCAR", 30m),
            ("BROWNIE", "HARINA", 80m),
            ("BROWNIE", "CHOCOLATE", 50m),
            ("BROWNIE", "HUEVOS", 1m),
            ("BROWNIE", "NUECES", 20m),
            ("BROWNIE", "MANTEQUILLA", 30m),
            ("SANDWICH-DE-POLLO", "PAN", 1m),
            ("SANDWICH-DE-POLLO", "POLLO", 100m),
            ("SANDWICH-DE-POLLO", "LECHUGA", 2m),
            ("EMPANADA-DE-CARNE", "HARINA", 100m),
            ("EMPANADA-DE-CARNE", "CARNE", 80m),
            ("ENSALADA-CESAR", "LECHUGA", 1m),
            ("ENSALADA-CESAR", "POLLO", 100m),
            ("ENSALADA-CESAR", "QUESO", 20m)
        };

        foreach (IGrouping<string, (string Producto, string Insumo, decimal Cantidad)> grupo in recetas.GroupBy(r => r.Producto))
        {
            Producto producto = db.Productos.FirstOrDefault(p => p.Codigo == grupo.Key);

            if (producto == null)
            {
                continue;
            }

            bool tieneReceta = db.RecetasIngredientes.Any(r => r.ProductoId == producto.Id);

            if (tieneReceta)
            {
                continue;
            }

            foreach ((string productoCodigo, string insumoCodigo, decimal cantidad) in grupo)
            {
                if (!insumos.TryGetValue(insumoCodigo, out Insumo insumo))
                {
                    continue;
                }

                db.RecetasIngredientes.Add(new Receta_Ingrediente
                {
                    ProductoId = producto.Id,
                    InsumoId = insumo.Id,
                    Cantidad = cantidad
                });
            }

            db.SaveChanges();
        }
    }
}
