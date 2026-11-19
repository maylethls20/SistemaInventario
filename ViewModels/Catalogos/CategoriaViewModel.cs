using System.ComponentModel.DataAnnotations;
namespace SistemaInventario.ViewModels.Catalogos;
public class CategoriaViewModel : RegistroCatalogoViewModel
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(60, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string Nombre { get; set; } = "";
    [StringLength(200, ErrorMessage = "El campo {0} admite hasta {1} caracteres."), Display(Name = "Descripción")] public string? Descripcion { get; set; }
}
