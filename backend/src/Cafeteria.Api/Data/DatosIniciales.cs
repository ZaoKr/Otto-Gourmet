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
            ("Repostería", "reposteria", "Postres y panadería artesanal."),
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
            ("CAFE-AMERICANO", "Café americano", "Café negro recién pasado, intenso y aromático.", 6.00m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1509042239860-f550ce710b93?auto=format&fit=crop&w=600&q=80"),
            ("CAPPUCCINO", "Cappuccino", "Espresso con leche vaporizada y espuma cremosa.", 9.50m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1572442388796-11668a67e53d?auto=format&fit=crop&w=600&q=80"),
            ("LATTE", "Latte", "Espresso suave con abundante leche cremosa.", 9.00m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1561882468-9110e03e0f78?auto=format&fit=crop&w=600&q=80"),
            ("CHOCOLATE-CALIENTE", "Chocolate caliente", "Chocolate con leche y un toque de canela.", 8.00m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1542990253-0d0f5be5f0ed?auto=format&fit=crop&w=600&q=80"),
            ("TE-VERDE", "Té verde", "Té verde natural en hebras, ligero y refrescante.", 5.00m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1627435601361-ec25f5b1d0e5?auto=format&fit=crop&w=600&q=80"),
            ("MOCACCINO", "Mocaccino", "Espresso con chocolate, leche y crema batida.", 11.00m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1534778101976-62847782c213?auto=format&fit=crop&w=600&q=80"),
            ("MACCHIATO", "Macchiato", "Espresso manchado con un toque de espuma de leche.", 8.50m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1485808191679-5f86510681a2?auto=format&fit=crop&w=600&q=80"),

            ("COLD-BREW", "Cold brew", "Café frío de extracción lenta, suave y refrescante.", 10.00m,
                "Bebidas frías", "https://images.unsplash.com/photo-1517701550927-30cf4ba1dba5?auto=format&fit=crop&w=600&q=80"),
            ("FRAPPE-DE-CAFE", "Frappé de café", "Café frío con hielo y crema batida.", 12.50m,
                "Bebidas frías", "https://images.unsplash.com/photo-1572490122747-3968b75cc699?auto=format&fit=crop&w=600&q=80"),
            ("LIMONADA-FROZEN", "Limonada frozen", "Limón, hielo y un toque de azúcar.", 9.00m,
                "Bebidas frías", "https://images.unsplash.com/photo-1523371683702-7e1e7b7a28c5?auto=format&fit=crop&w=600&q=80"),
            ("JUGO-DE-NARANJA", "Jugo de naranja", "Jugo natural de naranja recién exprimida.", 8.00m,
                "Bebidas frías", "https://images.unsplash.com/photo-1613478223719-2ab802602423?auto=format&fit=crop&w=600&q=80"),
            ("ICED-LATTE", "Iced latte", "Latte frío servido con hielo.", 10.50m,
                "Bebidas frías", "https://images.unsplash.com/photo-1517701604599-bb29b565090c?auto=format&fit=crop&w=600&q=80"),
            ("SMOOTHIE-FRUTOS-ROJOS", "Smoothie de frutos rojos", "Batido cremoso de frutos rojos con yogurt.", 13.00m,
                "Bebidas frías", "https://images.unsplash.com/photo-1505252585461-04db1eb84625?auto=format&fit=crop&w=600&q=80"),
            ("TE-HELADO", "Té helado", "Té negro frío con limón y hielo.", 7.50m,
                "Bebidas frías", "https://images.unsplash.com/photo-1556679343-c7306c1976bc?auto=format&fit=crop&w=600&q=80"),

            ("CROISSANT", "Croissant", "Croissant de mantequilla, hojaldrado y dorado.", 6.50m,
                "Repostería", "https://images.unsplash.com/photo-1555507036-ab1f4038808a?auto=format&fit=crop&w=600&q=80"),
            ("CHEESECAKE", "Cheesecake", "Porción de cheesecake con salsa de frutos rojos.", 11.00m,
                "Repostería", "https://images.unsplash.com/photo-1533134242443-d4fd215305ad?auto=format&fit=crop&w=600&q=80"),
            ("MUFFIN-DE-ARANDANOS", "Muffin de arándanos", "Muffin esponjoso con arándanos frescos.", 7.50m,
                "Repostería", "https://images.unsplash.com/photo-1607958996333-41aef7caefaa?auto=format&fit=crop&w=600&q=80"),
            ("BROWNIE", "Brownie", "Brownie de chocolate con nueces.", 6.00m,
                "Repostería", "https://images.unsplash.com/photo-1564355808539-22fda35bed7e?auto=format&fit=crop&w=600&q=80"),
            ("TIRAMISU", "Tiramisú", "Clásico tiramisú con café y cacao.", 12.00m,
                "Repostería", "https://images.unsplash.com/photo-1571877227200-a0d98ea607e9?auto=format&fit=crop&w=600&q=80"),
            ("TARTA-DE-MANZANA", "Tarta de manzana", "Tarta casera de manzana con canela.", 10.00m,
                "Repostería", "https://images.unsplash.com/photo-1568571780765-9276ac8b75a2?auto=format&fit=crop&w=600&q=80"),
            ("GALLETAS-DE-AVENA", "Galletas de avena", "Galletas crujientes de avena y miel.", 5.50m,
                "Repostería", "https://images.unsplash.com/photo-1499636136210-6f4ee915583e?auto=format&fit=crop&w=600&q=80"),

            ("SANDWICH-DE-POLLO", "Sándwich de pollo", "Pan ciabatta con pollo a la plancha y vegetales frescos.", 13.00m,
                "Comida", "https://images.unsplash.com/photo-1528735602780-2552fd46c7af?auto=format&fit=crop&w=600&q=80"),
            ("EMPANADA-DE-CARNE", "Empanada de carne", "Empanada horneada rellena de carne sazonada.", 7.00m,
                "Comida", "https://images.unsplash.com/photo-1604467715878-83e57e8bc129?auto=format&fit=crop&w=600&q=80"),
            ("ENSALADA-CESAR", "Ensalada César", "Lechuga, pollo, queso parmesano y aderezo César.", 14.00m,
                "Comida", "https://images.unsplash.com/photo-1546793665-c74683f339c1?auto=format&fit=crop&w=600&q=80"),
            ("TOSTADAS-DE-PALTA", "Tostadas de palta", "Pan tostado con palta, tomate cherry y semillas.", 12.00m,
                "Comida", "https://images.unsplash.com/photo-1541519227354-08fa5d50c44d?auto=format&fit=crop&w=600&q=80"),
            ("HAMBURGUESA-CLASICA", "Hamburguesa clásica", "Hamburguesa de carne con queso, lechuga y tomate.", 18.00m,
                "Comida", "https://images.unsplash.com/photo-1568901346375-23c9450c58cd?auto=format&fit=crop&w=600&q=80"),
            ("WRAP-VEGETARIANO", "Wrap vegetariano", "Wrap de vegetales frescos con queso crema.", 13.50m,
                "Comida", "https://images.unsplash.com/photo-1626700051175-6818013e1d4f?auto=format&fit=crop&w=600&q=80"),
            ("PANQUEQUES", "Panqueques", "Panqueques con miel y frutas.", 10.50m,
                "Repostería", "https://images.unsplash.com/photo-1528207776546-365bb710ee93?auto=format&fit=crop&w=600&q=80"),
            ("WAFFLES", "Waffles", "Waffles crujientes con crema y frutos rojos.", 11.50m,
                "Repostería", "https://images.unsplash.com/photo-1562376552-0d160a2f238d?auto=format&fit=crop&w=600&q=80"),
            ("MILKSHAKE-CHOCOLATE", "Milkshake de chocolate", "Batido cremoso de chocolate con crema.", 12.00m,
                "Bebidas frías", "https://images.unsplash.com/photo-1572490122747-3968b75cc699?auto=format&fit=crop&w=600&q=80"),
            ("CAFE-HELADO", "Café helado", "Café frío servido con hielo y leche.", 9.50m,
                "Bebidas frías", "https://images.unsplash.com/photo-1461023058943-07fcbe16d735?auto=format&fit=crop&w=600&q=80"),
            ("PIZZA-MARGARITA", "Pizza margarita", "Pizza individual con tomate, mozzarella y albahaca.", 16.00m,
                "Comida", "https://images.unsplash.com/photo-1574071318508-1cdbab80d002?auto=format&fit=crop&w=600&q=80"),

            ("TE-CHAI", "Té chai", "Té especiado con leche cremosa.", 8.50m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1544787219-7f47ccb76574?auto=format&fit=crop&w=600&q=80"),
            ("CAFE-CON-LECHE", "Café con leche", "Espresso con leche caliente, clásico y suave.", 8.00m,
                "Bebidas calientes", "https://images.unsplash.com/photo-1511920170033-f8396924c348?auto=format&fit=crop&w=600&q=80"),
            ("JUGO-MANZANA", "Jugo de manzana", "Jugo natural de manzana recién exprimida.", 7.50m,
                "Bebidas frías", "https://images.unsplash.com/photo-1576506295286-5cda18df43e7?auto=format&fit=crop&w=600&q=80"),
            ("LIMONADA-CLASICA", "Limonada clásica", "Limonada fresca con limón natural y hielo.", 7.00m,
                "Bebidas frías", "https://images.unsplash.com/photo-1513558161293-cdaf765ed2fd?auto=format&fit=crop&w=600&q=80"),
            ("TARTA-CHOCOLATE", "Tarta de chocolate", "Tarta húmeda de chocolate con ganache.", 12.50m,
                "Repostería", "https://images.unsplash.com/photo-1578985545062-69928b1d9587?auto=format&fit=crop&w=600&q=80"),
            ("DONAS-GLASEADAS", "Donas glaseadas", "Donas suaves con glaseado dulce.", 6.50m,
                "Repostería", "https://images.unsplash.com/photo-1551024506-0bccd828d307?auto=format&fit=crop&w=600&q=80"),
            ("ENSALADA-QUINOA", "Ensalada de quinoa", "Quinoa con vegetales frescos y aderezo ligero.", 15.00m,
                "Comida", "https://images.unsplash.com/photo-1512621776951-a57141f2eefd?auto=format&fit=crop&w=600&q=80"),
            ("PANINI-JAMON-QUESO", "Panini de jamón y queso", "Panini caliente con jamón, queso y tomate.", 14.50m,
                "Comida", "https://images.unsplash.com/photo-1528735602780-2552fd46c7af?auto=format&fit=crop&w=600&q=80")
        };

        foreach ((string codigo, string nombre, string descripcion, decimal precio, string nombreCategoria, string imgUrl) in definiciones)
        {
            if (!categorias.TryGetValue(nombreCategoria, out Categoria categoria))
            {
                continue;
            }

            Producto producto = db.Productos.FirstOrDefault(p => p.Codigo == codigo || p.Nombre == nombre);

            if (producto == null)
            {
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
            else
            {
                if (string.IsNullOrWhiteSpace(producto.Codigo))
                {
                    producto.Codigo = codigo;
                }

                if (string.IsNullOrWhiteSpace(producto.Descripcion))
                {
                    producto.Descripcion = descripcion;
                }

                if (string.IsNullOrWhiteSpace(producto.ImgUrl))
                {
                    producto.ImgUrl = imgUrl;
                }
            }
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
            ("CREMA", "Crema", "ml", 500m, 2000m),
            ("PALTA", "Palta", "und", 5m, 20m),
            ("TOMATE", "Tomate", "und", 5m, 30m),
            ("YOGURT", "Yogurt", "ml", 500m, 2000m),
            ("FRUTOS-ROJOS", "Frutos rojos", "g", 200m, 1000m),
            ("MANZANA", "Manzana", "und", 10m, 40m),
            ("AVENA", "Avena", "g", 300m, 2000m),
            ("MIEL", "Miel", "ml", 200m, 1000m),
            ("CARNE-HAMBURGUESA", "Carne de hamburguesa", "und", 10m, 40m),
            ("PAN-HAMBURGUESA", "Pan de hamburguesa", "und", 10m, 40m),
            ("QUESO-LAMINADO", "Queso laminado", "g", 200m, 1000m),
            ("TORTILLA", "Tortilla de harina", "und", 10m, 50m)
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
            ("ENSALADA-CESAR", "QUESO", 20m),
            ("MOCACCINO", "CAFE-GRANO", 18m),
            ("MOCACCINO", "CHOCOLATE", 20m),
            ("MOCACCINO", "LECHE", 180m),
            ("MOCACCINO", "CREMA", 30m),
            ("ICED-LATTE", "CAFE-GRANO", 18m),
            ("ICED-LATTE", "LECHE", 200m),
            ("ICED-LATTE", "AGUA", 50m),
            ("TIRAMISU", "CAFE-GRANO", 10m),
            ("TIRAMISU", "QUESO", 80m),
            ("TIRAMISU", "HUEVOS", 1m),
            ("TIRAMISU", "AZUCAR", 25m),
            ("TIRAMISU", "CREMA", 60m),
            ("MACCHIATO", "CAFE-GRANO", 18m),
            ("MACCHIATO", "LECHE", 30m),
            ("SMOOTHIE-FRUTOS-ROJOS", "FRUTOS-ROJOS", 150m),
            ("SMOOTHIE-FRUTOS-ROJOS", "YOGURT", 150m),
            ("SMOOTHIE-FRUTOS-ROJOS", "AZUCAR", 10m),
            ("TE-HELADO", "TE-VERDE-INSUMO", 5m),
            ("TE-HELADO", "AGUA", 300m),
            ("TE-HELADO", "LIMON", 1m),
            ("TE-HELADO", "AZUCAR", 15m),
            ("TARTA-DE-MANZANA", "HARINA", 120m),
            ("TARTA-DE-MANZANA", "MANZANA", 2m),
            ("TARTA-DE-MANZANA", "AZUCAR", 30m),
            ("TARTA-DE-MANZANA", "MANTEQUILLA", 40m),
            ("GALLETAS-DE-AVENA", "AVENA", 100m),
            ("GALLETAS-DE-AVENA", "HARINA", 50m),
            ("GALLETAS-DE-AVENA", "MIEL", 30m),
            ("GALLETAS-DE-AVENA", "MANTEQUILLA", 30m),
            ("TOSTADAS-DE-PALTA", "PAN", 2m),
            ("TOSTADAS-DE-PALTA", "PALTA", 1m),
            ("TOSTADAS-DE-PALTA", "TOMATE", 1m),
            ("HAMBURGUESA-CLASICA", "PAN-HAMBURGUESA", 1m),
            ("HAMBURGUESA-CLASICA", "CARNE-HAMBURGUESA", 1m),
            ("HAMBURGUESA-CLASICA", "QUESO-LAMINADO", 30m),
            ("HAMBURGUESA-CLASICA", "LECHUGA", 1m),
            ("HAMBURGUESA-CLASICA", "TOMATE", 1m),
            ("WRAP-VEGETARIANO", "TORTILLA", 1m),
            ("WRAP-VEGETARIANO", "LECHUGA", 1m),
            ("WRAP-VEGETARIANO", "TOMATE", 1m),
            ("WRAP-VEGETARIANO", "QUESO", 30m)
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
