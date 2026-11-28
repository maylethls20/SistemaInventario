using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace SistemaInventario.ViewModels.Auditoria;
public class AuditoriaViewModel : IValidatableObject
{
    [DataType(DataType.Date)] public DateOnly? Desde { get; set; }
    [DataType(DataType.Date)] public DateOnly? Hasta { get; set; }
    [StringLength(450, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string? ResponsableId { get; set; }
    [StringLength(100, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string? Accion { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una página válida.")] public int Pagina { get; set; } = 1;
    [BindNever] public int Total { get; set; }
    public int Paginas => Math.Max(1, (Total + 49) / 50);
    [BindNever] public List<SelectListItem> Responsables { get; set; } = new();
    [BindNever] public List<SelectListItem> Acciones { get; set; } = new();
    [BindNever] public List<FilaAuditoria> Filas { get; set; } = new();
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Desde.HasValue && Hasta.HasValue && Desde > Hasta)
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.");
        if (Desde?.Year == 9999 || Hasta?.Year == 9999)
            yield return new ValidationResult("Seleccione fechas anteriores al año 9999.");
    }
}
public record FilaAuditoria(int Id, DateTime FechaUtc, string Responsable, string Accion,
    string Entidad, string RegistroId, string Descripcion);
