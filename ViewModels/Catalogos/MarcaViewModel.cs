using System.ComponentModel.DataAnnotations;
namespace SistemaInventario.ViewModels.Catalogos;
public class MarcaViewModel : RegistroCatalogoViewModel
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(60, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string Nombre { get; set; } = "";
}
