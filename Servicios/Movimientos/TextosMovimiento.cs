using SistemaInventario.Models.Enums;

namespace SistemaInventario.Servicios.Movimientos;

public static class TextosMovimiento
{
    public static string Tipo(TipoMovimiento tipo) => tipo switch
    {
        TipoMovimiento.Compra => "Compra",
        TipoMovimiento.InventarioInicial => "Inventario inicial",
        TipoMovimiento.Salida => "Salida",
        TipoMovimiento.DevolucionProveedor => "Devolución a proveedor",
        TipoMovimiento.Ajuste => "Ajuste",
        TipoMovimiento.Anulacion => "Anulación",
        _ => tipo.ToString()
    };

    public static string Estado(EstadoMovimiento estado) =>
        estado == EstadoMovimiento.Vigente ? "Vigente" : "Anulado";

    // Las fechas se guardan en UTC. Costa Rica usa UTC-6 todo el año (igual que ServicioAuditoria).
    public static string Fecha(DateTime utc) => utc.AddHours(-6).ToString("dd/MM/yyyy HH:mm");
}
