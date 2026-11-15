using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations
{
    public class PermisoConfiguration
        : IEntityTypeConfiguration<Permiso>
    {
        public void Configure(EntityTypeBuilder<Permiso> builder)
        {
            builder.HasKey(p => p.PermisoId);

            builder.Property(p => p.Codigo)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(p => p.Codigo)
                .IsUnique();

            builder.Property(p => p.Descripcion)
                .IsRequired()
                .HasMaxLength(200);
        }
    }
}