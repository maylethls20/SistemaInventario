using System.ComponentModel.DataAnnotations;

namespace SistemaInventario.ViewModels
{
    public class CambiarEstadoUsuarioViewModel
    {
        [Required(ErrorMessage = "Debe identificar al usuario.")]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debe indicar el estado solicitado.")]
        public bool? Activo { get; set; }
    }
}