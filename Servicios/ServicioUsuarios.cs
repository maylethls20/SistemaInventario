using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Resultados;
using SistemaInventario.ViewModels;

namespace SistemaInventario.Servicios
{
    public class ServicioUsuarios(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        public async Task<List<UsuarioListadoViewModel>> ConsultarAsync()
        {
            return await context.Users
                .AsNoTracking()
                .OrderBy(u => u.UserName)
                .Select(u => new UsuarioListadoViewModel
                {
                    Id = u.Id,
                    Nombre = u.Nombre,
                    Usuario = u.UserName ?? string.Empty,
                    Activo = u.Activo,
                    Correo = u.Email,
                    CorreoConfirmado = u.EmailConfirmed,

                    Roles = (
                        from asignacion in context.UserRoles
                        join rol in context.Roles
                            on asignacion.RoleId equals rol.Id
                        where asignacion.UserId == u.Id
                        orderby rol.Name
                        select rol.Name ?? string.Empty
                    ).ToList()
                })
                .ToListAsync();
        }

        public async Task<List<ApplicationRole>> ObtenerRolesAsync()
        {
            return await context.Roles
                .AsNoTracking()
                .OrderBy(r => r.Name)
                .ToListAsync();
        }

        public async Task<ResultadoOperacion> CrearAsync(
            string nombre,
            string usuario,
            string contrasena,
            bool activo,
            IReadOnlyCollection<string>? rolesSeleccionados,
            string responsableId,
            string? correo = null)
        {
            nombre = nombre?.Trim() ?? string.Empty;
            usuario = usuario?.Trim() ?? string.Empty;

            if (nombre.Length == 0 || nombre.Length > 100)
            {
                return ResultadoOperacion.Fallido(
                    "El nombre es obligatorio y admite hasta 100 caracteres.");
            }

            if (usuario.Length == 0 || usuario.Length > 50)
            {
                return ResultadoOperacion.Fallido(
                    "El usuario es obligatorio y admite hasta 50 caracteres.");
            }

            if (string.IsNullOrWhiteSpace(contrasena) ||
                contrasena.Length < 8)
            {
                return ResultadoOperacion.Fallido(
                    "La contraseña debe tener al menos 8 caracteres.");
            }

            correo = CorreoUsuario.Normalizar(correo);
            if (!CorreoUsuario.EsValido(correo))
                return ResultadoOperacion.Fallido("Ingrese un correo electrónico válido de hasta 256 caracteres.");

            var idsRoles = rolesSeleccionados?
                .Distinct()
                .ToArray() ?? Array.Empty<string>();

            if (idsRoles.Length == 0 ||
                idsRoles.Any(string.IsNullOrWhiteSpace))
            {
                return ResultadoOperacion.Fallido(
                    "Seleccione al menos un rol válido.");
            }

            if (string.IsNullOrWhiteSpace(responsableId))
            {
                return ResultadoOperacion.Fallido(
                    "No se pudo identificar al usuario responsable.");
            }

            await using var transaccion =
                await context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            if (!await EsAdministradorActivoAsync(responsableId))
            {
                return ResultadoOperacion.Fallido(
                    "No tiene autorización para realizar esta operación.");
            }

            var roles = await context.Roles
                .Where(r => idsRoles.Contains(r.Id))
                .ToListAsync();

            if (roles.Count != idsRoles.Length ||
                roles.Any(r => string.IsNullOrWhiteSpace(r.Name)))
            {
                return ResultadoOperacion.Fallido(
                    "Uno o más roles seleccionados ya no están disponibles.");
            }

            var existente = await userManager.FindByNameAsync(usuario);

            if (existente is not null)
            {
                return ResultadoOperacion.Fallido(
                    "El nombre de usuario ya está registrado.");
            }

            if (correo is not null && await context.Users.AnyAsync(u => u.NormalizedEmail == userManager.NormalizeEmail(correo)))
                return ResultadoOperacion.Fallido("El correo electrónico ya está registrado.");

            var cuenta = new ApplicationUser
            {
                Nombre = nombre,
                UserName = usuario,
                Email = correo,
                EmailConfirmed = false,
                Activo = activo
            };

            var resultadoCreacion = await userManager.CreateAsync(
                cuenta, contrasena);

            if (!resultadoCreacion.Succeeded)
            {
                return ResultadoOperacion.Fallido(
                    resultadoCreacion.Errors
                        .Select(e => e.Description)
                        .ToArray());
            }

            var resultadoRoles = await userManager.AddToRolesAsync(
                cuenta,
                roles.Select(r => r.Name!));

            if (!resultadoRoles.Succeeded)
            {
                return ResultadoOperacion.Fallido(
                    resultadoRoles.Errors
                        .Select(e => e.Description)
                        .ToArray());
            }

            context.RegistrosAuditoria.Add(new RegistroAuditoria
            {
                UsuarioId = responsableId,
                FechaHora = DateTime.UtcNow,
                Accion = "CreacionUsuario",
                EntidadAfectada = "Usuario",
                RegistroAfectadoId = cuenta.Id,
                Descripcion =
                    "Se creó la cuenta y se asignaron sus roles iniciales."
            });

            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return ResultadoOperacion.Correcto();
        }

        public async Task<ResultadoOperacion> CambiarEstadoAsync(
            string usuarioId,
            bool activo,
            string responsableId)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return ResultadoOperacion.Fallido(
                    "Debe identificar al usuario.");
            }

            if (string.IsNullOrWhiteSpace(responsableId))
            {
                return ResultadoOperacion.Fallido(
                    "No se pudo identificar al usuario responsable.");
            }

            await using var transaccion =
                await context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            if (!await EsAdministradorActivoAsync(responsableId))
            {
                return ResultadoOperacion.Fallido(
                    "No tiene autorización para realizar esta operación.");
            }

            var cuenta = await userManager.FindByIdAsync(usuarioId);

            if (cuenta is null)
            {
                return ResultadoOperacion.Fallido(
                    "El usuario no existe.");
            }

            // Obtiene el estado actual dentro de la transacción,
            // incluso si Identity ya había cargado esta cuenta.
            await context.Entry(cuenta).ReloadAsync();

            if (cuenta.Activo == activo)
            {
                return ResultadoOperacion.Fallido(
                    activo
                        ? "El usuario ya está activo."
                        : "El usuario ya está inactivo.");
            }

            if (activo)
            {
                var roles = await userManager.GetRolesAsync(cuenta);

                if (roles.Count == 0)
                {
                    return ResultadoOperacion.Fallido(
                        "No se puede activar una cuenta sin roles.");
                }
            }
            else
            {
                var esAdministrador = await userManager.IsInRoleAsync(
                    cuenta,
                    RolesSistema.Administrador);

                if (esAdministrador)
                {
                    var nombreAdministradorNormalizado =
                        userManager.NormalizeName(
                            RolesSistema.Administrador);

                    var administradoresActivos = await (
                        from usuario in context.Users
                        join asignacion in context.UserRoles
                            on usuario.Id equals asignacion.UserId
                        join rol in context.Roles
                            on asignacion.RoleId equals rol.Id
                        where usuario.Activo
                            && rol.NormalizedName ==
                                nombreAdministradorNormalizado
                        select usuario.Id
                    )
                    .Distinct()
                    .CountAsync();

                    if (administradoresActivos <= 1)
                    {
                        return ResultadoOperacion.Fallido(
                            "No se puede desactivar al último administrador activo.");
                    }
                }
            }

            cuenta.Activo = activo;

            var resultadoActualizacion =
                await userManager.UpdateAsync(cuenta);

            if (!resultadoActualizacion.Succeeded)
            {
                return ResultadoOperacion.Fallido(
                    resultadoActualizacion.Errors
                        .Select(e => e.Description)
                        .ToArray());
            }

            // Invalida las cookies emitidas antes del cambio.
            var resultadoSesion =
                await userManager.UpdateSecurityStampAsync(cuenta);

            if (!resultadoSesion.Succeeded)
            {
                return ResultadoOperacion.Fallido(
                    "No fue posible actualizar la seguridad de la cuenta.");
            }

            context.RegistrosAuditoria.Add(new RegistroAuditoria
            {
                UsuarioId = responsableId,
                FechaHora = DateTime.UtcNow,
                Accion = activo
                    ? "ActivacionUsuario"
                    : "DesactivacionUsuario",
                EntidadAfectada = "Usuario",
                RegistroAfectadoId = cuenta.Id,
                Descripcion = activo
                    ? "Se activó la cuenta de usuario."
                    : "Se desactivó la cuenta de usuario."
            });

            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return ResultadoOperacion.Correcto();
        }

        private async Task<bool> EsAdministradorActivoAsync(
            string usuarioId)
        {
            var nombreAdministradorNormalizado =
                userManager.NormalizeName(RolesSistema.Administrador);

            return await (
                from usuario in context.Users
                join asignacion in context.UserRoles
                    on usuario.Id equals asignacion.UserId
                join rol in context.Roles
                    on asignacion.RoleId equals rol.Id
                where usuario.Id == usuarioId
                    && usuario.Activo
                    && rol.NormalizedName == nombreAdministradorNormalizado
                select usuario.Id
            ).AnyAsync();
        }
    }
}