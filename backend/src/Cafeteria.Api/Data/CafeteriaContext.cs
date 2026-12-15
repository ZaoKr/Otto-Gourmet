using Cafeteria.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Cafeteria.Api.Data;

public class CafeteriaContext : DbContext
{
    public CafeteriaContext(DbContextOptions<CafeteriaContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Sesion> Sesiones { get; set; }
    public DbSet<Genero> Generos { get; set; }
    public DbSet<Rol> Roles { get; set; }
    public DbSet<Empleado> Empleados { get; set; }
    public DbSet<Empleado_Rol> EmpleadoRoles { get; set; }
    public DbSet<Cliente> Clientes { get; set; }
    public DbSet<DatoFiscal> DatosFiscales { get; set; }
    public DbSet<Categoria> Categorias { get; set; }
    public DbSet<Producto> Productos { get; set; }
    public DbSet<Unidad_Medida> UnidadesMedida { get; set; }
    public DbSet<Insumo> Insumos { get; set; }
    public DbSet<Receta_Ingrediente> RecetaIngredientes { get; set; }
    public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
    public DbSet<Mesa> Mesas { get; set; }
    public DbSet<Reserva> Reservas { get; set; }
    public DbSet<EstadoPedido> EstadosPedido { get; set; }
    public DbSet<Pedido> Pedidos { get; set; }
    public DbSet<PedidoMesa> PedidoMesas { get; set; }
    public DbSet<PedidoItem> PedidoItems { get; set; }
    public DbSet<PedidoItemNota> PedidoItemNotas { get; set; }
    public DbSet<CajaTurno> CajasTurnos { get; set; }
    public DbSet<MetodoPago> MetodosPago { get; set; }
    public DbSet<Pago> Pagos { get; set; }
    public DbSet<DetallePago> DetallePagos { get; set; }
    public DbSet<Factura> Facturas { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
        {
            modelBuilder.Entity<Pedido>()
                .Property(p => p.FechaCreacion)
                .HasColumnType("timestamp without time zone");

            modelBuilder.Entity<Sesion>()
                .Property(s => s.ExpiraEn)
                .HasColumnType("timestamp without time zone");
        }

        // Índices únicos
        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.Correo)
            .IsUnique();

        modelBuilder.Entity<Sesion>()
            .HasIndex(s => s.Token)
            .IsUnique();

        // Llaves primarias w
        modelBuilder.Entity<Empleado_Rol>()
            .HasKey(er => new { er.EmpleadoId, er.RolId });

        modelBuilder.Entity<Receta_Ingrediente>()
            .HasKey(ri => new { ri.ProductoId, ri.InsumoId });


        modelBuilder.Entity<Usuario>()
            .HasOne(u => u.Cliente)
            .WithOne(c => c.Usuario)
            .HasForeignKey<Cliente>(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Usuario>()
            .HasOne(u => u.Empleado)
            .WithOne(e => e.User)
            .HasForeignKey<Empleado>(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        // Catálogo y Pedidos
        modelBuilder.Entity<Producto>()
            .HasOne(p => p.Categoria)
            .WithMany(c => c.Productos)
            .HasForeignKey(p => p.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Pedido>()
            .HasOne(p => p.Mesero)
            .WithMany()
            .HasForeignKey(p => p.IdMesero)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Pedido>()
            .HasOne(p => p.Cliente)
            .WithMany(c => c.Pedidos)
            .HasForeignKey(p => p.IdCliente)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PedidoItem>()
            .HasOne(i => i.Pedido)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.IdPedido)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PedidoItem>()
            .HasOne(i => i.Producto)
            .WithMany(p => p.PedidoItems)
            .HasForeignKey(i => i.IdProducto)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Sesion>()
            .HasOne(s => s.Usuario)
            .WithMany()
            .HasForeignKey(s => s.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
