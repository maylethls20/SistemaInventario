using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SistemaInventario.ViewModels
{
    public class EditarUsuarioViewModel
    {
        [Required(ErrorMessage = "Debe identificar al usuario.")]
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Abra nuevamente el formulario de edición.")]
        public string Version { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese el nombre.")]
        [StringLength(100,
            ErrorMessage = "El nombre admite hasta 100 caracteres.")]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese el nombre de usuario.")]
        [StringLength(50,
            ErrorMessage = "El usuario admite hasta 50 caracteres.")]
        [Display(Name = "Usuario")]
        public string Usuario { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
        [StringLength(256, ErrorMessage = "El correo admite hasta 256 caracteres.")]
        [Display(Name = "Correo electrónico")]
        public string? Correo { get; set; }

        [Required(ErrorMessage = "Seleccione al menos un rol.")]
        [MinLength(1,
            ErrorMessage = "Seleccione al menos un rol.")]
        [Display(Name = "Roles")]
        public List<string> RolesSeleccionados { get; set; } = new();

        [BindNever]
        public List<SelectListItem> RolesDisponibles { get; set; } = new();
    }
}
