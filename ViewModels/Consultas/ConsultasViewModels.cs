using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaInventario.Models.Enums;

namespace SistemaInventario.ViewModels.Consultas;

public class FiltroFechas : IValidatableObject
{
    [DataType(DataType.Date), Display(Name = "Fecha inicial")]
    public DateOnly? Desde { get; set; }
    [DataType(DataType.Date), Display(Name = "Fecha final")]
    public DateOnly? Hasta { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una página válida.")]
    public int Pagina { get; set; } = 1;
    public bool Consultar { get; set; }
    [BindNever] public bool Consultado { get; set; }
    [BindNever] public int Total { get; set; }
    public int Paginas => Math.Max(1, (int)Math.Ceiling(Total / 25d));
    public virtual IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Desde.HasValue && Hasta.HasValue && Desde > Hasta)
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.");
        if (Desde?.Year == 9999 || Hasta?.Year == 9999)
            yield return new ValidationResult("Seleccione fechas anteriores al año 9999.");
    }
}

public sealed class HistorialViewModel : FiltroFechas
{
    [Required(ErrorMessage = "Seleccione un producto."), Range(1, int.MaxValue, ErrorMessage = "Seleccione un producto válido.")]
    [Display(Name = "Producto")]
    public int? ProductoId { get; set; }
    [BindNever] public List<SelectListItem> Productos { get; set; } = [];
    [BindNever] public List<FilaMovimientoConsulta> Filas { get; set; } = [];
}

public sealed class ReporteMovimientosViewModel : FiltroFechas
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un producto válido."), Display(Name = "Producto")]
    public int? ProductoId { get; set; }
    [EnumDataType(typeof(TipoMovimiento), ErrorMessage = "Seleccione un tipo de movimiento válido.")]
    [Display(Name = "Tipo de movimiento")]
    public TipoMovimiento? Tipo { get; set; }
    [BindNever] public List<SelectListItem> Productos { get; set; } = [];
    [BindNever] public List<FilaMovimientoConsulta> Filas { get; set; } = [];
    [BindNever] public List<TotalProductoConsulta> Totales { get; set; } = [];
    public override IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        foreach (var error in base.Validate(context)) yield return error;
        if (!Desde.HasValue) yield return new ValidationResult("Ingrese la fecha inicial.", [nameof(Desde)]);
        if (!Hasta.HasValue) yield return new ValidationResult("Ingrese la fecha final.", [nameof(Hasta)]);
    }
}

public sealed class ConsultaComprasViewModel : FiltroFechas
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un proveedor válido."), Display(Name = "Proveedor")]
    public int? ProveedorId { get; set; }
    [StringLength(100, ErrorMessage = "La referencia admite hasta 100 caracteres."), Display(Name = "Referencia de factura")]
    public string? Referencia { get; set; }
    [BindNever] public List<SelectListItem> Proveedores { get; set; } = [];
    [BindNever] public List<FilaCompraConsulta> Filas { get; set; } = [];
}

public record FilaMovimientoConsulta(int Id, int ProductoId, string Codigo, string Producto, DateTime FechaUtc,
    TipoMovimiento Tipo, int Cantidad, int Efecto, string? Referencia, string? Motivo,
    EstadoMovimiento Estado, string Responsable, int? MovimientoAnuladoId, int? CompraOrigenId);
public record TotalProductoConsulta(int ProductoId, string Codigo, string Producto, long Aumentos, long Disminuciones)
{
    public long Diferencia => Aumentos - Disminuciones;
}
public record FilaCompraConsulta(int Id, DateTime FechaUtc, string Proveedor, string? Referencia,
    EstadoMovimiento Estado, string Responsable, long Recibidas, long Devueltas);
public sealed record DetalleCompraConsulta(FilaCompraConsulta Compra, List<LineaCompraConsulta> Lineas);
public record LineaCompraConsulta(int ProductoId, string Codigo, string Producto, int Recibidas, long Devueltas);
