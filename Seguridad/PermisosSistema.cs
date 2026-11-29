namespace SistemaInventario.Seguridad
{
    public static class PermisosSistema
    {
        public const string AdministrarUsuarios = "Usuarios.Administrar";
        public const string AdministrarRoles = "Roles.Administrar";

        public const string AdministrarProductos = "Productos.Administrar";
        public const string ConsultarProductos = "Productos.Consultar";
        public const string AdministrarCategorias = "Categorias.Administrar";
        public const string AdministrarMarcas = "Marcas.Administrar";
        public const string AdministrarProveedores = "Proveedores.Administrar";

        public const string RegistrarEntradas = "Entradas.Registrar";
        public const string RegistrarSalidas = "Salidas.Registrar";
        public const string RegistrarDevoluciones = "Devoluciones.Registrar";
        public const string RegistrarAjustes = "Ajustes.Registrar";
        public const string AnularMovimientos = "Movimientos.Anular";

        public const string ConsultarExistencias = "Existencias.Consultar";
        public const string ConfigurarMinimos = "Existencias.ConfigurarMinimos";
        public const string ConsultarAlertas = "Alertas.Consultar";
        public const string ConsultarHistorial = "Historial.Consultar";
        public const string ConsultarReportes = "Reportes.Consultar";
        public const string ConsultarCompras = "Compras.Consultar";
        public const string ConsultarAuditoria = "Auditoria.Consultar";
    }
}