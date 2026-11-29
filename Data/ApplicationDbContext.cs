using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data.Configurations;
using SistemaInventario.Models;

namespace SistemaInventario.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
    {
        public DbSet<Categoria> Categorias => Set<Categoria>();
        public DbSet<Marca> Marcas => Set<Marca>();
        public DbSet<Proveedor> Proveedores => Set<Proveedor>();
        public DbSet<Producto> Productos => Set<Producto>();
        public DbSet<ImagenProducto> ImagenesProductos => Set<ImagenProducto>();
        public DbSet<Permiso> Permisos => Set<Permiso>();
        public DbSet<RegistroAuditoria> RegistrosAuditoria =>
    Set<RegistroAuditoria>();

        public DbSet<RolPermiso> RolesPermisos => Set<RolPermiso>();

        public DbSet<Movimiento> Movimientos => Set<Movimiento>();

        public DbSet<DetalleMovimiento> DetallesMovimiento =>
            Set<DetalleMovimiento>();

        protected override void OnModelCreating(ModelBuilder builder)   
        {
            base.OnModelCreating(builder);

            builder.ApplyConfiguration(new ApplicationUserConfiguration());
            builder.ApplyConfiguration(new ApplicationRoleConfiguration());

            builder.ApplyConfiguration(new CategoriaConfiguration());
            builder.ApplyConfiguration(new MarcaConfiguration());
            builder.ApplyConfiguration(new ProveedorConfiguration());
            builder.ApplyConfiguration(new ProductoConfiguration());
            builder.ApplyConfiguration(new ImagenProductoConfiguration());
            builder.ApplyConfiguration(new PermisoConfiguration());
            builder.ApplyConfiguration(new RolPermisoConfiguration());
            builder.ApplyConfiguration(new RegistroAuditoriaConfiguration());
            builder.ApplyConfiguration(new MovimientoConfiguration());
            builder.ApplyConfiguration(new DetalleMovimientoConfiguration());
        }
    }
}