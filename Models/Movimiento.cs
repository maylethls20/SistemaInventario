using SistemaInventario.Models.Enums;

namespace SistemaInventario.Models
{
    public class Movimiento
    {
        public int MovimientoId { get; set; }

        public string UsuarioId { get; set; } = string.Empty;

        public int? ProveedorId { get; set; }

        public int? CompraOrigenId { get; set; }

        public int? MovimientoAnuladoId { get; set; }

        public TipoMovimiento TipoMovimiento { get; set; }

        public DateTime FechaRegistro { get; set; }

        public string? ReferenciaDocumento { get; set; }

        public string? Motivo { get; set; }

        public EstadoMovimiento Estado { get; set; }
            = EstadoMovimiento.Vigente;

        // Identificador único del formulario que originó el movimiento.
        // Evita aplicar dos veces la misma operación por reenvíos o doble clic.
        public Guid? ClaveOperacion { get; set; }

        public ApplicationUser Usuario { get; set; } = null!;

        public Proveedor? Proveedor { get; set; }

        public Movimiento? CompraOrigen { get; set; }

        public Movimiento? MovimientoAnulado { get; set; }

        public ICollection<DetalleMovimiento> Detalles { get; set; }
    =   new List<DetalleMovimiento>();
    }
}