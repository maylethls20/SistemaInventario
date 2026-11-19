using System.ComponentModel.DataAnnotations;
namespace SistemaInventario.ViewModels.Catalogos;
public class ProveedorViewModel : RegistroCatalogoViewModel
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(30, ErrorMessage = "El campo {0} admite hasta {1} caracteres."), Display(Name = "Identificación")] public string Identificacion { get; set; } = "";
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(100, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string Nombre { get; set; } = "";
    [StringLength(20, ErrorMessage = "El campo {0} admite hasta {1} caracteres."), Display(Name = "Teléfono")] public string? Telefono { get; set; }
    [StringLength(100, ErrorMessage = "El campo {0} admite hasta {1} caracteres."), EmailAddress(ErrorMessage = "Ingrese un correo válido.")] public string? Correo { get; set; }
}
