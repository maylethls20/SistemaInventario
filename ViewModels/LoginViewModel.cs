using System.ComponentModel.DataAnnotations;

namespace SistemaInventario.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Ingrese su nombre de usuario.")]
        [StringLength(50,
            ErrorMessage = "El usuario admite hasta 50 caracteres.")]
        [Display(Name = "Usuario")]
        public string Usuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese su contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Contrasena { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }
}