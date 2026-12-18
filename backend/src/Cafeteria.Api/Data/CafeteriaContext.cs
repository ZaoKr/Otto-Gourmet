using Cafeteria.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Data;

public class CafeteriaContext : DbContext
{
    public CafeteriaContext(DbContextOptions<CafeteriaContext> options) : base(options)
    {
    }

    public DbSet<Genero> Generos { get; set; }
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Sesion> Sesiones { get; set; }
    public DbSet<Cliente> Clientes { get; set; }
    public DbSet<Empleado> Empleados { get; set; }
    public DbSet<Rol> Roles { get; set; }
    public DbSet<Empleado_Rol> EmpleadosRoles { get; set; }
    public DbSet<DatoFiscal> DatosFiscales { get; set; }
    public DbSet<Categoria> Categorias { get; set; }
    public DbSet<Producto> Productos { get; set; }
    public DbSet<Unidad_Medida> UnidadesMedida { get; set; }
    public DbSet<Insumo> Insumos { get; set; }
    public DbSet<Receta_Ingrediente> RecetasIngredientes { get; set; }
    public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
    public DbSet<Mesa> Mesas { get; set; }
    public DbSet<Reserva> Reservas { get; set; }
    public DbSet<EstadoPedido> EstadosPedido { get; set; }
    public DbSet<Pedido> Pedidos { get; set; }
    public DbSet<PedidoItem> PedidoItems { get; set; }
    public DbSet<PedidoItemNota> PedidosItemsNotas { get; set; }
    public DbSet<PedidoMesa> PedidosMesas { get; set; }
    public DbSet<CajaTurno> CajasTurnos { get; set; }
    public DbSet<Pago> Pagos { get; set; }
    public DbSet<DetallePago> DetallesPago { get; set; }
    public DbSet<MetodoPago> MetodosPago { get; set; }
    public DbSet<Factura> Facturas { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Genero>(e =>
        {
            e.ToTable("Generos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.Nombre).IsUnique().HasDatabaseName("ux_generos_nombre");
        });

        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("Usuarios");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
            e.Property(x => x.Apellido).HasColumnName("apellido").HasMaxLength(255).IsRequired();
            e.Property(x => x.Correo).HasColumnName("email").HasMaxLength(255).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.GeneroId).HasColumnName("id_genero");
            e.HasIndex(x => x.Correo).IsUnique().HasDatabaseName("ux_usuarios_email");
            e.HasOne(x => x.Genero)
                .WithMany(g => g.Usuarios)
                .HasForeignKey(x => x.GeneroId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Sesion>(e =>
        {
            e.ToTable("Sesiones");
            e.HasKey(x => x.Id);
            e.Property(x => x.UsuarioId).HasColumnName("id_usuario");
            e.Property(x => x.Token).HasColumnName("token").HasMaxLength(255).IsRequired();
            e.Property(x => x.FechaCreacion).HasColumnName("fecha_inicio");
            e.Property(x => x.FechaExpiracion).HasColumnName("fecha_expiracion");
            e.HasIndex(x => x.Token).IsUnique().HasDatabaseName("ux_sesiones_token");
            e.HasOne(x => x.Usuario)
                .WithMany(u => u.Sesiones)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Cliente>(e =>
        {
            e.ToTable("Clientes");
            e.HasKey(x => x.UsuarioId);
            e.Property(x => x.UsuarioId).HasColumnName("id_usuario").ValueGeneratedNever();
            e.HasOne(x => x.Usuario)
                .WithOne(u => u.Cliente)
                .HasForeignKey<Cliente>(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DatoFiscal>(e =>
        {
            e.ToTable("Clientes_Datos_Fiscales");
            e.HasKey(x => x.Id);
            e.Property(x => x.ClienteId).HasColumnName("id_cliente");
            e.Property(x => x.RazonSocial).HasColumnName("razon_social").HasMaxLength(255).IsRequired();
            e.Property(x => x.NumeroDocumento).HasColumnName("numero_documento").HasMaxLength(50).IsRequired();
            e.Property(x => x.TipoDocumento).HasColumnName("tipo_documento").HasMaxLength(50).IsRequired();
            e.HasIndex(x => new { x.ClienteId, x.NumeroDocumento })
                .IsUnique()
                .HasDatabaseName("ux_datos_fiscales_cliente_documento");
            e.HasOne(x => x.Cliente)
                .WithMany(c => c.DatosFiscales)
                .HasForeignKey(x => x.ClienteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Empleado>(e =>
        {
            e.ToTable("Empleados");
            e.HasKey(x => x.UsuarioId);
            e.Property(x => x.UsuarioId).HasColumnName("id_usuario").ValueGeneratedNever();
            e.Property(x => x.Estado).HasColumnName("activo").HasDefaultValue(true);
            e.HasOne(x => x.User)
                .WithOne(u => u.Empleado)
                .HasForeignKey<Empleado>(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Rol>(e =>
        {
            e.ToTable("Roles");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(255);
            e.Property(x => x.Estado).HasColumnName("estado").HasDefaultValue(true);
            e.HasIndex(x => x.Nombre).IsUnique().HasDatabaseName("ux_roles_nombre");
        });

        modelBuilder.Entity<Empleado_Rol>(e =>
        {
            e.ToTable("Empleados_Roles");
            e.HasKey(x => new { x.EmpleadoId, x.RolId });
            e.Property(x => x.EmpleadoId).HasColumnName("id_usuario");
            e.Property(x => x.RolId).HasColumnName("id_rol");
            e.HasOne(x => x.Empleado)
                .WithMany(em => em.EmpleadoRoles)
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Rol)
                .WithMany(r => r.EmpleadoRoles)
                .HasForeignKey(x => x.RolId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Categoria>(e =>
        {
            e.ToTable("Categorias");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
            e.Property(x => x.Slug).HasColumnName("slug").HasMaxLength(255).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(255);
            e.Property(x => x.Estado).HasColumnName("estado").HasDefaultValue(true);
            e.HasIndex(x => x.Nombre).IsUnique().HasDatabaseName("ux_categorias_nombre");
            e.HasIndex(x => x.Slug).IsUnique().HasDatabaseName("ux_categorias_slug");
        });

        modelBuilder.Entity<Producto>(e =>
        {
            e.ToTable("Productos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Codigo).HasColumnName("codigo").HasMaxLength(255).IsRequired();
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(255);
            e.Property(x => x.Precio).HasColumnName("precio").HasPrecision(10, 2);
            e.Property(x => x.ImgUrl).HasColumnName("img").HasMaxLength(255);
            e.Property(x => x.Disponible).HasColumnName("estado").HasDefaultValue(true);
            e.Property(x => x.CategoriaId).HasColumnName("id_categoria");
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("ux_productos_codigo");
            e.HasOne(x => x.Categoria)
                .WithMany(c => c.Productos)
                .HasForeignKey(x => x.CategoriaId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Unidad_Medida>(e =>
        {
            e.ToTable("Unidades_Medida");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(100).IsRequired();
            e.Property(x => x.Abreviatura).HasColumnName("abreviatura").HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Nombre).IsUnique().HasDatabaseName("ux_unidades_medida_nombre");
            e.HasIndex(x => x.Abreviatura).IsUnique().HasDatabaseName("ux_unidades_medida_abreviatura");
        });

        modelBuilder.Entity<Insumo>(e =>
        {
            e.ToTable("Insumos");
            e.HasKey(x => x.Id);
            e.Property(x => x.Codigo).HasColumnName("codigo").HasMaxLength(100).IsRequired();
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
            e.Property(x => x.Stock).HasColumnName("stock").HasPrecision(10, 3);
            e.Property(x => x.StockMinimo).HasColumnName("stock_minimo").HasPrecision(10, 3);
            e.Property(x => x.UnidadMedidaId).HasColumnName("id_unidad_medida");
            e.Property(x => x.Estado).HasColumnName("estado").HasDefaultValue(true);
            e.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("ux_insumos_codigo");
            e.HasIndex(x => x.Nombre).IsUnique().HasDatabaseName("ux_insumos_nombre");
            e.HasOne(x => x.UnidadMedida)
                .WithMany(u => u.Insumos)
                .HasForeignKey(x => x.UnidadMedidaId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Receta_Ingrediente>(e =>
        {
            e.ToTable("Recetas_Ingredientes");
            e.HasKey(x => new { x.ProductoId, x.InsumoId });
            e.Property(x => x.ProductoId).HasColumnName("id_producto");
            e.Property(x => x.InsumoId).HasColumnName("id_insumo");
            e.Property(x => x.Cantidad).HasColumnName("cantidad_requerida").HasPrecision(10, 3);
            e.HasOne(x => x.Producto)
                .WithMany(p => p.RecetaIngredientes)
                .HasForeignKey(x => x.ProductoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Insumo)
                .WithMany(i => i.Receta_Ingredientes)
                .HasForeignKey(x => x.InsumoId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<MovimientoInventario>(e =>
        {
            e.ToTable("Movimientos_Inventario");
            e.HasKey(x => x.Id);
            e.Property(x => x.InsumoId).HasColumnName("id_insumo");
            e.Property(x => x.UsuarioId).HasColumnName("id_usuario");
            e.Property(x => x.TipoMovimiento).HasColumnName("tipo_movimiento").HasMaxLength(50).IsRequired();
            e.Property(x => x.Cantidad).HasColumnName("cantidad").HasPrecision(10, 3);
            e.Property(x => x.Fecha).HasColumnName("fecha");
            e.Property(x => x.Descripcion).HasColumnName("motivo").HasMaxLength(255);
            e.HasOne(x => x.Insumo)
                .WithMany(i => i.MovimientosInventario)
                .HasForeignKey(x => x.InsumoId)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Usuario)
                .WithMany(u => u.MovimientosInventario)
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Mesa>(e =>
        {
            e.ToTable("Mesas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Numero).HasColumnName("numero_mesa");
            e.Property(x => x.Capacidad).HasColumnName("capacidad");
            e.Property(x => x.Estado).HasColumnName("estado").HasDefaultValue(true);
            e.HasIndex(x => x.Numero).IsUnique().HasDatabaseName("ux_mesas_numero");
        });

        modelBuilder.Entity<Reserva>(e =>
        {
            e.ToTable("Reservaciones");
            e.HasKey(x => x.Id);
            e.Property(x => x.ClienteId).HasColumnName("id_cliente");
            e.Property(x => x.MesaId).HasColumnName("id_mesa");
            e.Property(x => x.FechaHora).HasColumnName("fecha_hora_reserva");
            e.Property(x => x.CantidadPersonas).HasColumnName("cantidad_personas");
            e.Property(x => x.Estado).HasColumnName("estado").HasMaxLength(50).IsRequired();
            e.HasOne(x => x.Cliente)
                .WithMany(c => c.Reservas)
                .HasForeignKey(x => x.ClienteId)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Mesa)
                .WithMany(m => m.Reservas)
                .HasForeignKey(x => x.MesaId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<EstadoPedido>(e =>
        {
            e.ToTable("Estados_Pedido");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(50).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(255);
            e.HasIndex(x => x.Nombre).IsUnique().HasDatabaseName("ux_estados_pedido_nombre");
        });

        modelBuilder.Entity<Pedido>(e =>
        {
            e.ToTable("Pedidos");
            e.HasKey(x => x.Id);
            e.Property(x => x.IdEstado).HasColumnName("id_estado");
            e.Property(x => x.NotasGenerales).HasColumnName("notas_generales").HasMaxLength(255);
            e.Property(x => x.FechaCreacion).HasColumnName("fecha_create");
            e.Property(x => x.IdMesero).HasColumnName("id_mesero");
            e.Property(x => x.IdCliente).HasColumnName("id_cliente");
            e.Property(x => x.Total).HasColumnName("total").HasPrecision(10, 2).HasDefaultValue(0m);
            e.Property(x => x.MetodoPago).HasColumnName("metodo_pago").HasMaxLength(50).IsRequired();
            e.HasOne(x => x.Estado)
                .WithMany(es => es.Pedidos)
                .HasForeignKey(x => x.IdEstado)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Mesero)
                .WithMany()
                .HasForeignKey(x => x.IdMesero)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Cliente)
                .WithMany(c => c.Pedidos)
                .HasForeignKey(x => x.IdCliente)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PedidoItem>(e =>
        {
            e.ToTable("Pedidos_Items");
            e.HasKey(x => x.Id);
            e.Property(x => x.IdPedido).HasColumnName("id_pedido");
            e.Property(x => x.IdProducto).HasColumnName("id_producto");
            e.Property(x => x.Cantidad).HasColumnName("cantidad");
            e.Property(x => x.PrecioUnitario).HasColumnName("precio_uni").HasPrecision(10, 2);
            e.HasIndex(x => new { x.IdPedido, x.IdProducto })
                .IsUnique()
                .HasDatabaseName("ux_pedidos_items_pedido_producto");
            e.HasOne(x => x.Pedido)
                .WithMany(p => p.Items)
                .HasForeignKey(x => x.IdPedido)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Producto)
                .WithMany(pr => pr.PedidoItems)
                .HasForeignKey(x => x.IdProducto)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PedidoItemNota>(e =>
        {
            e.ToTable("Pedidos_Items_Notas");
            e.HasKey(x => x.Id);
            e.Property(x => x.PedidoItemId).HasColumnName("id_pedido_item");
            e.Property(x => x.Nota).HasColumnName("nota").HasMaxLength(255).IsRequired();
            e.HasOne(x => x.PedidoItem)
                .WithMany(i => i.Notas)
                .HasForeignKey(x => x.PedidoItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PedidoMesa>(e =>
        {
            e.ToTable("Pedidos_Mesas");
            e.HasKey(x => x.Id);
            e.Property(x => x.PedidoId).HasColumnName("id_pedido");
            e.Property(x => x.MesaId).HasColumnName("id_mesa");
            e.HasIndex(x => new { x.PedidoId, x.MesaId })
                .IsUnique()
                .HasDatabaseName("ux_pedidos_mesas_pedido_mesa");
            e.HasOne(x => x.Pedido)
                .WithMany(p => p.PedidoMesas)
                .HasForeignKey(x => x.PedidoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Mesa)
                .WithMany(m => m.PedidoMesas)
                .HasForeignKey(x => x.MesaId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<CajaTurno>(e =>
        {
            e.ToTable("Cajas_Turnos");
            e.HasKey(x => x.Id);
            e.Property(x => x.EmpleadoId).HasColumnName("id_empleado");
            e.Property(x => x.FechaApertura).HasColumnName("fecha_apertura");
            e.Property(x => x.FechaCierre).HasColumnName("fecha_cierre");
            e.Property(x => x.MontoApertura).HasColumnName("monto_inicial").HasPrecision(10, 2);
            e.Property(x => x.MontoCierre).HasColumnName("monto_final_declarado").HasPrecision(10, 2);
            e.Property(x => x.Estado).HasColumnName("estado");
            e.HasOne(x => x.Empleado)
                .WithMany(em => em.CajaTurnos)
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.NoAction);
            var indiceCajaAbierta = e.HasIndex(x => x.EmpleadoId)
                .IsUnique()
                .HasDatabaseName("ux_cajas_turnos_empleado_abierta");

            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                indiceCajaAbierta.HasFilter("\"estado\" = true");
            }
            else
            {
                indiceCajaAbierta.HasFilter("\"estado\" = 1");
            }
        });

        modelBuilder.Entity<Pago>(e =>
        {
            e.ToTable("Pagos");
            e.HasKey(x => x.Id);
            e.Property(x => x.PedidoId).HasColumnName("id_pedido");
            e.Property(x => x.TurnoCajaId).HasColumnName("id_turno_caja");
            e.Property(x => x.FechaPago).HasColumnName("fecha_pago");
            e.Property(x => x.Estado).HasColumnName("estado").HasDefaultValue(true);
            e.HasOne(x => x.Pedido)
                .WithMany(p => p.Pagos)
                .HasForeignKey(x => x.PedidoId)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.TurnoCaja)
                .WithMany(c => c.Pagos)
                .HasForeignKey(x => x.TurnoCajaId)
                .OnDelete(DeleteBehavior.NoAction);
            var indicePagoActivo = e.HasIndex(x => x.PedidoId)
                .IsUnique()
                .HasDatabaseName("ux_pagos_pedido_activo");

            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                indicePagoActivo.HasFilter("\"estado\" = true");
            }
            else
            {
                indicePagoActivo.HasFilter("\"estado\" = 1");
            }
        });

        modelBuilder.Entity<DetallePago>(e =>
        {
            e.ToTable("Detalle_Pagos");
            e.HasKey(x => x.Id);
            e.Property(x => x.PagoId).HasColumnName("id_pago");
            e.Property(x => x.MetodoPagoId).HasColumnName("id_metodo_pago");
            e.Property(x => x.Monto).HasColumnName("monto").HasPrecision(10, 2);
            e.Property(x => x.Referencia).HasColumnName("referencia").HasMaxLength(255);
            e.HasIndex(x => new { x.PagoId, x.MetodoPagoId })
                .IsUnique()
                .HasDatabaseName("ux_detalle_pagos_pago_metodo");
            e.HasOne(x => x.Pago)
                .WithMany(p => p.DetallePagos)
                .HasForeignKey(x => x.PagoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MetodoPago)
                .WithMany(m => m.DetallePagos)
                .HasForeignKey(x => x.MetodoPagoId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<MetodoPago>(e =>
        {
            e.ToTable("Metodos_Pago");
            e.HasKey(x => x.Id);
            e.Property(x => x.Nombre).HasColumnName("nombre").HasMaxLength(255).IsRequired();
            e.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(255);
            e.HasIndex(x => x.Nombre).IsUnique().HasDatabaseName("ux_metodos_pago_nombre");
        });

        modelBuilder.Entity<Factura>(e =>
        {
            e.ToTable("Facturas");
            e.HasKey(x => x.Id);
            e.Property(x => x.PagoId).HasColumnName("id_pago");
            e.Property(x => x.DatoFiscalId).HasColumnName("id_datos_fiscales");
            e.Property(x => x.NumeroFactura).HasColumnName("numero_factura").HasMaxLength(100).IsRequired();
            e.Property(x => x.CodigoControl).HasColumnName("codigo_autorizacion").HasMaxLength(255).IsRequired();
            e.Property(x => x.FechaEmision).HasColumnName("fecha_emision");
            e.Property(x => x.Estado).HasColumnName("estado");
            e.HasIndex(x => x.PagoId).IsUnique().HasDatabaseName("ux_facturas_pago");
            e.HasIndex(x => x.NumeroFactura).IsUnique().HasDatabaseName("ux_facturas_numero");
            e.HasOne(x => x.Pago)
                .WithOne(p => p.Factura)
                .HasForeignKey<Factura>(x => x.PagoId)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.DatoFiscal)
                .WithMany(d => d.Facturas)
                .HasForeignKey(x => x.DatoFiscalId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.FindProperty("Id") is Microsoft.EntityFrameworkCore.Metadata.IMutableProperty idProperty)
            {
                idProperty.SetColumnName("id");
            }
        }

        if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                    {
                        property.SetColumnType("timestamp without time zone");
                    }
                }
            }
        }
    }
}
