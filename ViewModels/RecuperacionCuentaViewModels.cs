using System.ComponentModel.DataAnnotations;

namespace SistemaInventario.ViewModels;

public sealed class SolicitarEnlaceCuentaViewModel
{
    [Required(ErrorMessage = "Ingrese su correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(256, ErrorMessage = "El correo admite hasta 256 caracteres.")]
    [Display(Name = "Correo electrónico")]
    public string Correo { get; set; } = "";
}

public class EnlaceCuentaViewModel
{
    [Required(ErrorMessage = "El enlace no es válido.")]
    [StringLength(450, ErrorMessage = "El enlace no es válido.")]
    public string UsuarioId { get; set; } = "";
    [Required(ErrorMessage = "El enlace no es válido.")]
    [StringLength(4096, ErrorMessage = "El enlace no es válido.")]
    public string Codigo { get; set; } = "";
}

public sealed class RestablecerContrasenaViewModel : EnlaceCuentaViewModel
{
    [Required(ErrorMessage = "Ingrese la nueva contraseña.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 128 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string Contrasena { get; set; } = "";
    [Required(ErrorMessage = "Repita la nueva contraseña.")]
    [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña")]
    public string Confirmacion { get; set; } = "";
}
