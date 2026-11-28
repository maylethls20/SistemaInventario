using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaInventario.Models.Enums;
using SistemaInventario.Servicios.Movimientos;

namespace SistemaInventario.ViewModels.Movimientos;

public enum TipoAjuste
{
    Aumento = 1,
    Disminucion = 2
}

public abstract class FormularioMovimientoViewModel
{
    // Se genera en el GET y viaja oculta en el formulario. Un mismo valor solo puede registrarse una vez.
    public Guid ClaveOperacion { get; set; }
}

public class LineaMovimientoViewModel
{
    [Display(Name = "Producto")]
    [Required(ErrorMessage = "Seleccione un producto.")]
    public int? ProductoId { get; set; }

    [Display(Name = "Cantidad")]
    [Required(ErrorMessage = "Ingrese la cantidad.")]
    [Range(1, NucleoMovimientos.CantidadMaxima, ErrorMessage = "La cantidad debe ser un número entero entre {1} y {2}.")]
    public int? Cantidad { get; set; }
}

public interface IFormularioLineas
{
    List<LineaMovimientoViewModel> Lineas { get; }
    List<SelectListItem> Productos { get; }
}

public class EntradaViewModel : FormularioMovimientoViewModel, IFormularioLineas, IValidatableObject
{
    [Display(Name = "Tipo de entrada")]
    [Required(ErrorMessage = "Seleccione el tipo de entrada.")]
    public TipoMovimiento? Tipo { get; set; } = TipoMovimiento.Compra;

    [Display(Name = "Proveedor")]
    public int? ProveedorId { get; set; }

    [Display(Name = "Referencia")]
    [Required(ErrorMessage = "La referencia es obligatoria.")]
    [StringLength(100, ErrorMessage = "La referencia admite hasta {1} caracteres.")]
    public string? Referencia { get; set; }

    public List<LineaMovimientoViewModel> Lineas { get; set; } = new();

    [BindNever] public List<SelectListItem> Productos { get; set; } = new();
    [BindNever] public List<SelectListItem> Proveedores { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Tipo is not null and not (TipoMovimiento.Compra or TipoMovimiento.InventarioInicial))
            yield return new ValidationResult("El tipo de entrada debe ser compra o inventario inicial.");
        if (Tipo == TipoMovimiento.Compra && ProveedorId is null)
            yield return new ValidationResult("Seleccione el proveedor de la compra.", [nameof(ProveedorId)]);
        foreach (var error in ValidacionLineas.Validar(Lineas)) yield return error;
    }
}

public class SalidaViewModel : FormularioMovimientoViewModel, IFormularioLineas, IValidatableObject
{
    [Display(Name = "Motivo")]
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(200, ErrorMessage = "El motivo admite hasta {1} caracteres.")]
    public string? Motivo { get; set; }

    public List<LineaMovimientoViewModel> Lineas { get; set; } = new();

    [BindNever] public List<SelectListItem> Productos { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext context) => ValidacionLineas.Validar(Lineas);
}

public class LineaDevolucionViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un registro válido.")]
    public int ProductoId { get; set; }

    [Display(Name = "Cantidad a devolver")]
    [Range(1, NucleoMovimientos.CantidadMaxima, ErrorMessage = "La cantidad a devolver debe ser un número entero entre {1} y {2}.")]
    public int? Cantidad { get; set; }

    [BindNever] public string Producto { get; set; } = "";
    [BindNever] public bool ProductoActivo { get; set; }
    [BindNever] public int Comprada { get; set; }
    [BindNever] public int Devuelta { get; set; }
    [BindNever] public int Pendiente { get; set; }
    [BindNever] public int Existencia { get; set; }
}

public class DevolucionViewModel : FormularioMovimientoViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una compra.")]
    public int CompraId { get; set; }

    [Display(Name = "Motivo")]
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(300, ErrorMessage = "El motivo admite hasta {1} caracteres.")]
    public string? Motivo { get; set; }

    public List<LineaDevolucionViewModel> Lineas { get; set; } = new();

    [BindNever] public DateTime FechaCompraUtc { get; set; }
    [BindNever] public string Proveedor { get; set; } = "";
    [BindNever] public bool ProveedorActivo { get; set; }
    [BindNever] public string? Referencia { get; set; }
}

public class AjusteViewModel : FormularioMovimientoViewModel
{
    [Display(Name = "Producto")]
    [Required(ErrorMessage = "Seleccione un producto.")]
    public int? ProductoId { get; set; }

    [Display(Name = "Tipo de ajuste")]
    [Required(ErrorMessage = "Seleccione si el ajuste es un aumento o una disminución.")]
    public TipoAjuste? Tipo { get; set; }

    [Display(Name = "Cantidad")]
    [Required(ErrorMessage = "Ingrese la cantidad.")]
    [Range(1, NucleoMovimientos.CantidadMaxima, ErrorMessage = "La cantidad debe ser un número entero entre {1} y {2}.")]
    public int? Cantidad { get; set; }

    [Display(Name = "Justificación")]
    [Required(ErrorMessage = "La justificación es obligatoria.")]
    [StringLength(300, ErrorMessage = "La justificación admite hasta {1} caracteres.")]
    public string? Justificacion { get; set; }

    [BindNever] public List<SelectListItem> Productos { get; set; } = new();
}

public record DetalleConsultaViewModel(string Producto, bool ProductoActivo, int Cantidad,
    int EfectoOriginal, int ExistenciaActual, int ExistenciaResultante);

public class AnulacionViewModel : FormularioMovimientoViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un movimiento.")]
    public int MovimientoId { get; set; }

    [Display(Name = "Motivo de la anulación")]
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(300, ErrorMessage = "El motivo admite hasta {1} caracteres.")]
    public string? Motivo { get; set; }

    [BindNever] public TipoMovimiento Tipo { get; set; }
    [BindNever] public EstadoMovimiento Estado { get; set; }
    [BindNever] public DateTime FechaUtc { get; set; }
    [BindNever] public string Responsable { get; set; } = "";
    [BindNever] public string? Proveedor { get; set; }
    [BindNever] public string? Referencia { get; set; }
    [BindNever] public string? MotivoOriginal { get; set; }
    [BindNever] public int? CompraOrigenId { get; set; }
    [BindNever] public List<DetalleConsultaViewModel> Detalles { get; set; } = new();
    [BindNever] public List<string> Impedimentos { get; set; } = new();
    public bool PuedeAnular => Impedimentos.Count == 0;
}

public record FilaMovimientoViewModel(int Id, DateTime FechaUtc, TipoMovimiento Tipo, string Responsable,
    string? Proveedor, string? Referencia, string? Motivo, int Productos, int Unidades);

public class FiltroAnulacionesViewModel
{
    [Display(Name = "Número de movimiento")]
    [Range(1, int.MaxValue, ErrorMessage = "Ingrese un número de movimiento válido.")]
    public int? Numero { get; set; }

    [Display(Name = "Tipo")]
    public TipoMovimiento? Tipo { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una página válida.")] public int Pagina { get; set; } = 1;
    [BindNever] public int Total { get; set; }
    public int Paginas => Math.Max(1, (Total + 24) / 25);
    [BindNever] public List<FilaMovimientoViewModel> Filas { get; set; } = new();
}

public record FilaCompraViewModel(int Id, DateTime FechaUtc, string Proveedor, string? Referencia,
    int Comprado, int Devuelto)
{
    public int Pendiente => Comprado - Devuelto;
}

public class FiltroComprasViewModel
{
    [Display(Name = "Número, referencia o proveedor")]
    [StringLength(100, ErrorMessage = "La búsqueda admite hasta {1} caracteres.")]
    public string? Buscar { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una página válida.")] public int Pagina { get; set; } = 1;
    [BindNever] public int Total { get; set; }
    public int Paginas => Math.Max(1, (Total + 24) / 25);
    [BindNever] public List<FilaCompraViewModel> Filas { get; set; } = new();
}

internal static class ValidacionLineas
{
    public static IEnumerable<ValidationResult> Validar(List<LineaMovimientoViewModel>? lineas)
    {
        if (lineas is null || lineas.Count == 0)
        {
            yield return new ValidationResult("Agregue al menos un producto.");
            yield break;
        }
        if (lineas.Count > NucleoMovimientos.MaximoLineas)
            yield return new ValidationResult($"Puede registrar hasta {NucleoMovimientos.MaximoLineas} productos por operación.");
        var repetidos = lineas.Where(l => l.ProductoId.HasValue).GroupBy(l => l.ProductoId).Any(g => g.Count() > 1);
        if (repetidos)
            yield return new ValidationResult("Hay productos repetidos. Indique cada producto una sola vez.");
    }
}
