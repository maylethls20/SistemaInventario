using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations
{
    public class ProveedorConfiguration
        : IEntityTypeConfiguration<Proveedor>
    {
        public void Configure(EntityTypeBuilder<Proveedor> builder)
        {
            builder.HasKey(p => p.ProveedorId);

            builder.Property(p => p.Identificacion)
                .IsRequired()
                .HasMaxLength(30);

            builder.HasIndex(p => p.Identificacion)
                .IsUnique();

            builder.Property(p => p.Nombre)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(p => p.Telefono)
                .HasMaxLength(20);

            builder.Property(p => p.Correo)
                .HasMaxLength(100);

            builder.Property(p => p.Activo)
                .IsRequired();
        }
    }
}