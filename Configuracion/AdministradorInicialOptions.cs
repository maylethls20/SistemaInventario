namespace SistemaInventario.Configuracion
{
    public class AdministradorInicialOptions
    {
        public const string Seccion = "AdministradorInicial";

        public bool Habilitado { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Usuario { get; set; } = string.Empty;

        public string Contrasena { get; set; } = string.Empty;
    }
}