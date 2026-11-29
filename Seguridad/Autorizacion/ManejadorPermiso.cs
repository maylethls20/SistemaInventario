using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;

namespace SistemaInventario.Seguridad.Autorizacion
{
    public class ManejadorPermiso(ApplicationDbContext db)
        : AuthorizationHandler<RequisitoPermiso>
    {
        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext contexto,
            RequisitoPermiso requisito)
        {
            if (contexto.User.Identity?.IsAuthenticated != true)
            {
                return;
            }

            var usuarioId = contexto.User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
            {
                return;
            }

            var soloAdministrador = requisito.Codigo switch
            {
                PermisosSistema.AdministrarUsuarios => true,
                PermisosSistema.AdministrarRoles => true,
                PermisosSistema.RegistrarAjustes => true,
                PermisosSistema.AnularMovimientos => true,
                PermisosSistema.ConsultarAuditoria => true,
                _ => false
            };

            var tienePermiso = await (
                from usuario in db.Users
                join usuarioRol in db.UserRoles
                    on usuario.Id equals usuarioRol.UserId
                join rol in db.Roles
                    on usuarioRol.RoleId equals rol.Id
                join rolPermiso in db.RolesPermisos
                    on rol.Id equals rolPermiso.RolId
                join permiso in db.Permisos
                    on rolPermiso.PermisoId equals permiso.PermisoId
                where usuario.Id == usuarioId
                    && usuario.Activo
                    && permiso.Codigo == requisito.Codigo
                    && (!soloAdministrador ||
                        rol.Name == RolesSistema.Administrador)
                select permiso.PermisoId
            ).AnyAsync();

            if (tienePermiso)
            {
                contexto.Succeed(requisito);
            }
        }
    }
}