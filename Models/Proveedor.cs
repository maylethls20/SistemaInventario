namespace SistemaInventario.Models
{
    public class Proveedor
    {
        public int ProveedorId { get; set; }

        public string Identificacion { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string? Telefono { get; set; }

        public string? Correo { get; set; }

        public bool Activo { get; set; } = true;
    }
}