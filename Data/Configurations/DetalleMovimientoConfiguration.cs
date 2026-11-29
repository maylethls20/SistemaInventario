using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations
{
    public class DetalleMovimientoConfiguration
        : IEntityTypeConfiguration<DetalleMovimiento>
    {
        public void Configure(EntityTypeBuilder<DetalleMovimiento> builder)
        {
            builder.HasKey(d => d.DetalleMovimientoId);

            builder.HasIndex(d => new
            {
                d.MovimientoId,
                d.ProductoId
            })
                .IsUnique();

            builder.HasOne(d => d.Movimiento)
                .WithMany(m => m.Detalles)
                .HasForeignKey(d => d.MovimientoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(d => d.Producto)
                .WithMany()
                .HasForeignKey(d => d.ProductoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.ToTable("DetallesMovimiento", table =>
            {
                table.HasCheckConstraint(
                    "CK_DetallesMovimiento_Cantidad",
                    "[Cantidad] > 0");

                table.HasCheckConstraint(
                    "CK_DetallesMovimiento_EfectoInventario",
                    "[EfectoInventario] IN (-1, 1)");
            });
        }
    }
}