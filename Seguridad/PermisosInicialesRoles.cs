namespace SistemaInventario.Seguridad
{
    public static class PermisosInicialesRoles
    {
        public static IReadOnlyList<string> ObtenerPermisos(string nombreRol)
        {
            return nombreRol switch
            {
                RolesSistema.Administrador =>
                    CatalogoPermisos.Todos
                        .Select(p => p.Codigo)
                        .ToList()
                        .AsReadOnly(),

                RolesSistema.EncargadoInventario =>
                    Array.AsReadOnly(new[]
                    {
                        PermisosSistema.AdministrarProductos,
                        PermisosSistema.ConsultarProductos,
                        PermisosSistema.AdministrarCategorias,
                        PermisosSistema.AdministrarMarcas,
                        PermisosSistema.AdministrarProveedores,
                        PermisosSistema.RegistrarEntradas,
                        PermisosSistema.RegistrarSalidas,
                        PermisosSistema.RegistrarDevoluciones,
                        PermisosSistema.ConsultarExistencias,
                        PermisosSistema.ConfigurarMinimos,
                        PermisosSistema.ConsultarAlertas,
                        PermisosSistema.ConsultarHistorial,
                        PermisosSistema.ConsultarReportes,
                        PermisosSistema.ConsultarCompras
                    }),

                RolesSistema.Consulta =>
                    Array.AsReadOnly(new[]
                    {
                        PermisosSistema.ConsultarProductos,
                        PermisosSistema.ConsultarExistencias,
                        PermisosSistema.ConsultarAlertas,
                        PermisosSistema.ConsultarHistorial,
                        PermisosSistema.ConsultarReportes
                    }),

                _ => throw new ArgumentException(
                    "El rol no pertenece a los roles iniciales del sistema.",
                    nameof(nombreRol))
            };
        }
    }
}