namespace SistemaInventario.Models
{
    public class DetalleMovimiento
    {
        public int DetalleMovimientoId { get; set; }

        public int MovimientoId { get; set; }

        public int ProductoId { get; set; }

        public int Cantidad { get; set; }

        public int EfectoInventario { get; set; }

        public Movimiento Movimiento { get; set; } = null!;

        public Producto Producto { get; set; } = null!;
    }
}