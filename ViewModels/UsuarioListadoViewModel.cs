namespace SistemaInventario.ViewModels
{
    public class UsuarioListadoViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string Usuario { get; set; } = string.Empty;

        public string? Correo { get; set; }

        public bool CorreoConfirmado { get; set; }

        public bool Activo { get; set; }

        public List<string> Roles { get; set; } = new();
    }
}