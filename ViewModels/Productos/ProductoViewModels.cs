using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaInventario.ViewModels.Catalogos;
namespace SistemaInventario.ViewModels.Productos;
public class MontoColonesAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is null ||
        value is decimal monto && monto >= 0 && monto <= 9999999999999999.99m && decimal.Round(monto, 2) == monto;
    public override string FormatErrorMessage(string name) => $"{name} debe ser un monto no negativo con un máximo de dos decimales.";
}
public class ProductoViewModel : RegistroCatalogoViewModel
{
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(30, ErrorMessage = "El campo {0} admite hasta {1} caracteres."), Display(Name = "Código")] public string Codigo { get; set; } = "";
    [Required(ErrorMessage = "El campo {0} es obligatorio."), StringLength(100, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string Nombre { get; set; } = "";
    [StringLength(300, ErrorMessage = "El campo {0} admite hasta {1} caracteres."), Display(Name = "Descripción")] public string? Descripcion { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una categoría válida."), Display(Name = "Categoría")] public int CategoriaId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una marca válida."), Display(Name = "Marca")] public int MarcaId { get; set; }
    [Required(ErrorMessage = "El campo {0} es obligatorio."), MontoColones, Display(Name = "Costo de referencia (CRC)")] public decimal? CostoReferencia { get; set; }
    [Required(ErrorMessage = "El campo {0} es obligatorio."), MontoColones, Display(Name = "Precio de venta (CRC)")] public decimal? PrecioVenta { get; set; }
    [Display(Name = "Imagen del producto")] public IFormFile? ArchivoImagen { get; set; }
    [Display(Name = "Quitar imagen actual")] public bool QuitarImagen { get; set; }
    [BindNever] public Guid? ImagenVersion { get; set; }
    [BindNever] public List<SelectListItem> Categorias { get; set; } = new();
    [BindNever] public List<SelectListItem> Marcas { get; set; } = new();
}
public class MinimoViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un registro válido.")] public int Id { get; set; }
    [Required(ErrorMessage = "El campo {0} es obligatorio.")] public string Version { get; set; } = "";
    [Required(ErrorMessage = "El campo {0} es obligatorio."), Range(0, int.MaxValue, ErrorMessage = "El campo {0} debe ser un número entero igual o mayor que cero."), Display(Name = "Existencia mínima")] public int? ExistenciaMinima { get; set; }
    [BindNever] public string Nombre { get; set; } = "";
}
public class FiltroProductosViewModel
{
    [StringLength(100, ErrorMessage = "El campo {0} admite hasta {1} caracteres.")] public string? Buscar { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un registro válido.")] public int? CategoriaId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione un registro válido.")] public int? MarcaId { get; set; }
    public bool? Activo { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una página válida.")] public int Pagina { get; set; } = 1;
    [BindNever] public List<SelectListItem> Categorias { get; set; } = new();
    [BindNever] public List<SelectListItem> Marcas { get; set; } = new();
    [BindNever] public ResultadoProductos Resultado { get; set; } = new();
}
public class ResultadoProductos
{
    public List<FilaProducto> Filas { get; set; } = new();
    public int Total { get; set; }
    public int Pagina { get; set; } = 1;
    public int Paginas => Math.Max(1, (Total + 24) / 25);
}
public class FilaProducto
{
    public Guid? ImagenVersion { get; set; }
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string Marca { get; set; } = "";
    public decimal CostoReferencia { get; set; }
    public decimal PrecioVenta { get; set; }
    public int ExistenciaActual { get; set; }
    public int ExistenciaMinima { get; set; }
    public bool Activo { get; set; }
    public string Version { get; set; } = "";
}
