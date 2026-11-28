using System.ComponentModel.DataAnnotations;
namespace SistemaInventario.ViewModels.Catalogos;
public abstract class RegistroCatalogoViewModel : IValidatableObject
{
    [Range(0, int.MaxValue, ErrorMessage = "El campo {0} debe ser un número entero igual o mayor que cero.")] public int Id { get; set; }
    public string? Version { get; set; }
    [Display(Name = "Activo")] public bool Activo { get; set; } = true;
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Id > 0 && string.IsNullOrWhiteSpace(Version))
            yield return new ValidationResult("Abra nuevamente el formulario de edición.");
    }
}
public class EstadoRegistroViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un registro válido.")] public int Id { get; set; }
    [Required(ErrorMessage = "El campo {0} es obligatorio.")] public string Version { get; set; } = "";
    [Required(ErrorMessage = "El campo {0} es obligatorio.")] public bool? Activo { get; set; }
}
