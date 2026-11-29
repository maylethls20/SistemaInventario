using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace SistemaInventario.ViewModels.Roles;
public class RolViewModel : IValidatableObject
{
    public string? Id { get; set; }
    public string? Version { get; set; }
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(50, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string Nombre { get; set; } = "";
    [StringLength(200, ErrorMessage = "El campo {0} admite hasta {1} caracteres."), Display(Name = "Descripción")] public string? Descripcion { get; set; }
    public List<int> PermisosSeleccionados { get; set; } = new();
    [BindNever] public List<OpcionPermiso> PermisosDisponibles { get; set; } = new();
    [BindNever] public bool EsAdministrador { get; set; }
    [BindNever] public int UsuariosAsignados { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!string.IsNullOrEmpty(Id) && string.IsNullOrWhiteSpace(Version))
            yield return new ValidationResult("Abra nuevamente la edición del rol.");
    }
}
public record OpcionPermiso(int Id, string Codigo, string Descripcion, bool SoloAdministrador);
public class EliminarRolViewModel
{
    [Required(ErrorMessage = "El campo {0} es obligatorio.")] public string Id { get; set; } = "";
    [Required(ErrorMessage = "El campo {0} es obligatorio.")] public string Version { get; set; } = "";
}
