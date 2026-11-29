using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations
{
    public class ProductoConfiguration
        : IEntityTypeConfiguration<Producto>
    {
        public void Configure(EntityTypeBuilder<Producto> builder)
        {
            builder.HasKey(p => p.ProductoId);

            builder.Property(p => p.Codigo)
                .IsRequired()
                .HasMaxLength(30);

            builder.HasIndex(p => p.Codigo)
                .IsUnique();

            builder.Property(p => p.Nombre)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(p => p.Descripcion)
                .HasMaxLength(300);

            builder.Property(p => p.CostoReferencia)
                .HasPrecision(18, 2);

            builder.Property(p => p.PrecioVenta)
                .HasPrecision(18, 2);

            builder.HasOne(p => p.Categoria)
                .WithMany()
                .HasForeignKey(p => p.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.Marca)
                .WithMany()
                .HasForeignKey(p => p.MarcaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.ToTable("Productos", table =>
            {
                table.HasCheckConstraint(
                    "CK_Productos_CostoReferencia",
                    "[CostoReferencia] >= 0");

                table.HasCheckConstraint(
                    "CK_Productos_PrecioVenta",
                    "[PrecioVenta] >= 0");

                table.HasCheckConstraint(
                    "CK_Productos_ExistenciaActual",
                    "[ExistenciaActual] >= 0");

                table.HasCheckConstraint(
                    "CK_Productos_ExistenciaMinima",
                    "[ExistenciaMinima] >= 0");
            });
        }
    }
}