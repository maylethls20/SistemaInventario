using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations
{
    public class MarcaConfiguration : IEntityTypeConfiguration<Marca>
    {
        public void Configure(EntityTypeBuilder<Marca> builder)
        {
            builder.HasKey(m => m.MarcaId);

            builder.Property(m => m.Nombre)
                .IsRequired()
                .HasMaxLength(60);

            builder.HasIndex(m => m.Nombre)
                .IsUnique();

            builder.Property(m => m.Activo)
                .IsRequired();
        }
    }
}