using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations
{
    public class MovimientoConfiguration
        : IEntityTypeConfiguration<Movimiento>
    {
        public void Configure(EntityTypeBuilder<Movimiento> builder)
        {
            builder.HasKey(m => m.MovimientoId);

            builder.Property(m => m.TipoMovimiento)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(m => m.Estado)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(m => m.FechaRegistro)
                .HasColumnType("datetime2");

            builder.Property(m => m.ReferenciaDocumento)
                .HasMaxLength(100);

            builder.Property(m => m.Motivo)
                .HasMaxLength(300);

            builder.HasOne(m => m.Usuario)
                .WithMany()
                .HasForeignKey(m => m.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.Proveedor)
                .WithMany()
                .HasForeignKey(m => m.ProveedorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.CompraOrigen)
                .WithMany()
                .HasForeignKey(m => m.CompraOrigenId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(m => m.MovimientoAnulado)
                .WithOne()
                .HasForeignKey<Movimiento>(m => m.MovimientoAnuladoId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(m => m.MovimientoAnuladoId)
                .IsUnique()
                .HasFilter("[MovimientoAnuladoId] IS NOT NULL");

            builder.HasIndex(m => m.FechaRegistro);

            builder.HasIndex(m => m.ClaveOperacion)
                .IsUnique()
                .HasFilter("[ClaveOperacion] IS NOT NULL");

            builder.ToTable("Movimientos", table =>
            {
                table.HasCheckConstraint(
                    "CK_Movimientos_TipoMovimiento",
                    "[TipoMovimiento] IN ('Compra', 'InventarioInicial', " +
                    "'Salida', 'DevolucionProveedor', 'Ajuste', 'Anulacion')");

                table.HasCheckConstraint(
                    "CK_Movimientos_Estado",
                    "[Estado] IN ('Vigente', 'Anulado')");
            });
        }
    }
}