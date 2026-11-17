namespace SistemaInventario.ViewModels
{
    public class ExistenciaViewModel
    {
        public int ProductoId { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string Categoria { get; set; } = string.Empty;

        public string Marca { get; set; } = string.Empty;

        public int ExistenciaActual { get; set; }

        public bool Activo { get; set; }
    }
}