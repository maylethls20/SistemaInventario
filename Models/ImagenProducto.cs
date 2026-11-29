namespace SistemaInventario.Models;

// Separada del producto para no cargar archivos al consultar existencias o movimientos.
public class ImagenProducto
{
    public int ProductoId { get; set; }
    public byte[] Contenido { get; set; } = [];
    public string TipoContenido { get; set; } = string.Empty;
    public Producto Producto { get; set; } = null!;
}
