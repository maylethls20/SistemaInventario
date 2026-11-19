namespace SistemaInventario.Seguridad;
public static class PermisosReservados
{
    public static bool SoloAdministrador(string codigo) => codigo is
        PermisosSistema.AdministrarUsuarios or PermisosSistema.AdministrarRoles or
        PermisosSistema.RegistrarAjustes or PermisosSistema.AnularMovimientos or PermisosSistema.ConsultarAuditoria;
}
