namespace SistemaInventario.Seguridad
{
    public static class CatalogoPermisos
    {
        public static IReadOnlyList<(string Codigo, string Descripcion)> Todos
        { get; } = Array.AsReadOnly(
                new (string Codigo, string Descripcion)[]
                {
                    (PermisosSistema.AdministrarUsuarios,
                        "Crear, consultar, modificar, desactivar y reactivar usuarios."),

                    (PermisosSistema.AdministrarRoles,
                        "Administrar roles, sus permisos y asignaciones a usuarios."),

                    (PermisosSistema.AdministrarProductos,
                        "Crear, consultar, modificar, desactivar y reactivar productos."),

                    (PermisosSistema.ConsultarProductos,
                        "Consultar, buscar y filtrar productos."),

                    (PermisosSistema.AdministrarCategorias,
                        "Crear, consultar, modificar, desactivar y reactivar categorías."),

                    (PermisosSistema.AdministrarMarcas,
                        "Crear, consultar, modificar, desactivar y reactivar marcas."),

                    (PermisosSistema.AdministrarProveedores,
                        "Crear, consultar, modificar, desactivar y reactivar proveedores."),

                    (PermisosSistema.RegistrarEntradas,
                        "Registrar compras y entradas de inventario inicial."),

                    (PermisosSistema.RegistrarSalidas,
                        "Registrar salidas de productos."),

                    (PermisosSistema.RegistrarDevoluciones,
                        "Registrar devoluciones a proveedores vinculadas con compras."),

                    (PermisosSistema.RegistrarAjustes,
                        "Registrar ajustes de aumento o disminución del inventario."),

                    (PermisosSistema.AnularMovimientos,
                        "Anular movimientos mediante una operación que los revierta."),

                    (PermisosSistema.ConsultarExistencias,
                        "Consultar las existencias de productos activos e inactivos."),

                    (PermisosSistema.ConfigurarMinimos,
                        "Configurar las existencias mínimas de los productos."),

                    (PermisosSistema.ConsultarAlertas,
                        "Consultar productos activos con existencias bajas."),

                    (PermisosSistema.ConsultarHistorial,
                        "Consultar el historial de movimientos de un producto."),

                    (PermisosSistema.ConsultarReportes,
                        "Consultar reportes de movimientos por período."),

                    (PermisosSistema.ConsultarCompras,
                        "Consultar entradas por compra y sus devoluciones relacionadas."),

                    (PermisosSistema.ConsultarAuditoria,
                        "Consultar la bitácora de auditoría.")
                });
    }
}