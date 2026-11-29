using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;

namespace SistemaInventario.Data.Configurations;

public class ImagenProductoConfiguration : IEntityTypeConfiguration<ImagenProducto>
{
    public void Configure(EntityTypeBuilder<ImagenProducto> builder)
    {
        builder.HasKey(i => i.ProductoId);
        builder.Property(i => i.Contenido).IsRequired();
        builder.Property(i => i.TipoContenido).HasMaxLength(10).IsRequired();
        builder.HasOne(i => i.Producto).WithOne(p => p.Imagen)
            .HasForeignKey<ImagenProducto>(i => i.ProductoId).OnDelete(DeleteBehavior.Cascade);
        builder.ToTable("ImagenesProductos", t =>
        {
            t.HasCheckConstraint("CK_ImagenesProductos_Tamano", "DATALENGTH([Contenido]) BETWEEN 1 AND 2097152");
            t.HasCheckConstraint("CK_ImagenesProductos_Tipo", "[TipoContenido] IN ('image/jpeg', 'image/png')");
        });
    }
}
