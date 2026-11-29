namespace SistemaInventario.Models
{
    public class Producto
    {
        public int ProductoId { get; set; }

        public int CategoriaId { get; set; }

        public int MarcaId { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string? Descripcion { get; set; }

        public decimal CostoReferencia { get; set; }

        public decimal PrecioVenta { get; set; }

        public int ExistenciaActual { get; set; }

        public int ExistenciaMinima { get; set; }

        public bool Activo { get; set; } = true;

        // Cambia al reemplazar la imagen; las consultas no cargan sus bytes.
        public Guid? ImagenVersion { get; set; }

        public ImagenProducto? Imagen { get; set; }

        public Categoria Categoria { get; set; } = null!;

        public Marca Marca { get; set; } = null!;
    }
}