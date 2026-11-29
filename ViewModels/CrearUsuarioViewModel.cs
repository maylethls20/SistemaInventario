using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SistemaInventario.ViewModels
{
    public class CrearUsuarioViewModel
    {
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

        [Required(ErrorMessage = "Ingrese la contraseña inicial.")]
        [MinLength(8,
            ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña inicial")]
        public string Contrasena { get; set; } = string.Empty;

        [Display(Name = "Cuenta activa")]
        public bool Activo { get; set; } = true;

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