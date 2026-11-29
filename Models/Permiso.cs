namespace SistemaInventario.Models
{
    public class Permiso
    {
        public int PermisoId { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;
    }
}