using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations
{
    public class CategoriaConfiguration : IEntityTypeConfiguration<Categoria>
    {
        public void Configure(EntityTypeBuilder<Categoria> builder)
        {
            builder.HasKey(c => c.CategoriaId);

            builder.Property(c => c.Nombre)
                .IsRequired()
                .HasMaxLength(60);

            builder.HasIndex(c => c.Nombre)
                .IsUnique();

            builder.Property(c => c.Descripcion)
                .HasMaxLength(200);

            builder.Property(c => c.Activo)
                .IsRequired();
        }
    }
}