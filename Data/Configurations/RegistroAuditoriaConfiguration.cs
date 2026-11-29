using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaInventario.Models;


namespace SistemaInventario.Data.Configurations
{
    public class RegistroAuditoriaConfiguration
        : IEntityTypeConfiguration<RegistroAuditoria>
    {
        public void Configure(EntityTypeBuilder<RegistroAuditoria> builder)
        {
            builder.HasKey(a => a.AuditoriaId);

            builder.Property(a => a.FechaHora)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(a => a.Accion)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(a => a.EntidadAfectada)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(a => a.RegistroAfectadoId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(a => a.Descripcion)
                .IsRequired()
                .HasMaxLength(1000);

            builder.HasOne(a => a.Usuario)
                .WithMany()
                .HasForeignKey(a => a.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(a => a.FechaHora);
        }
    }
}