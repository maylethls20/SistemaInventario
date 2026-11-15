namespace SistemaInventario.Models
{
    public class Marca
    {
        public int MarcaId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;
    }
}