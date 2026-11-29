namespace SistemaInventario.Models
{
    public class RegistroAuditoria
    {
        public int AuditoriaId { get; set; }

        public string UsuarioId { get; set; } = string.Empty;

        public DateTime FechaHora { get; set; }

        public string Accion { get; set; } = string.Empty;

        public string EntidadAfectada { get; set; } = string.Empty;

        public string RegistroAfectadoId { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public ApplicationUser Usuario { get; set; } = null!;
    }
}