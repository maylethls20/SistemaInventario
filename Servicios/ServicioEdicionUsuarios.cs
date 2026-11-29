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
    public class ServicioEdicionUsuarios(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        public async Task<EditarUsuarioViewModel?> ObtenerAsync(string id)
        {
            return await context.Users
                .AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new EditarUsuarioViewModel
                {
                    Id = u.Id,
                    Version = u.ConcurrencyStamp ?? string.Empty,
                    Nombre = u.Nombre,
                    Usuario = u.UserName ?? string.Empty,
                    Correo = u.Email,

                    RolesSeleccionados = context.UserRoles
                        .Where(asignacion => asignacion.UserId == u.Id)
                        .Select(asignacion => asignacion.RoleId)
                        .ToList()
                })
                .SingleOrDefaultAsync();
        }

        public async Task<ResultadoOperacion> ActualizarAsync(
            EditarUsuarioViewModel modelo,
            string responsableId)
        {
            var nombre = modelo.Nombre?.Trim() ?? string.Empty;
            var usuario = modelo.Usuario?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(modelo.Id) ||
                string.IsNullOrWhiteSpace(modelo.Version))
            {
                return ResultadoOperacion.Fallido(
                    "La solicitud no es válida. Abra nuevamente la edición.");
            }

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

            var correo = CorreoUsuario.Normalizar(modelo.Correo);
            if (!CorreoUsuario.EsValido(correo))
                return ResultadoOperacion.Fallido("Ingrese un correo electrónico válido de hasta 256 caracteres.");

            var idsRoles = modelo.RolesSeleccionados?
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

            var nombreAdministradorNormalizado =
                userManager.NormalizeName(RolesSistema.Administrador);

            var responsableAutorizado = await (
                from cuentaResponsable in context.Users
                join asignacion in context.UserRoles
                    on cuentaResponsable.Id equals asignacion.UserId
                join rol in context.Roles
                    on asignacion.RoleId equals rol.Id
                where cuentaResponsable.Id == responsableId
                    && cuentaResponsable.Activo
                    && rol.NormalizedName ==
                        nombreAdministradorNormalizado
                select cuentaResponsable.Id
            ).AnyAsync();

            if (!responsableAutorizado)
            {
                return ResultadoOperacion.Fallido(
                    "No tiene autorización para realizar esta operación.");
            }

            var cuenta = await userManager.FindByIdAsync(modelo.Id);

            if (cuenta is null)
            {
                return ResultadoOperacion.Fallido(
                    "El usuario no existe.");
            }

            await context.Entry(cuenta).ReloadAsync();

            if (!string.Equals(
                cuenta.ConcurrencyStamp,
                modelo.Version,
                StringComparison.Ordinal))
            {
                return ResultadoOperacion.Fallido(
                    "La cuenta cambió desde que abrió el formulario. " +
                    "Vuelva al listado y abra nuevamente la edición.");
            }

            var rolesSeleccionados = await context.Roles
                .Where(r => idsRoles.Contains(r.Id))
                .ToListAsync();

            if (rolesSeleccionados.Count != idsRoles.Length ||
                rolesSeleccionados.Any(
                    r => string.IsNullOrWhiteSpace(r.Name)))
            {
                return ResultadoOperacion.Fallido(
                    "Uno o más roles seleccionados ya no están disponibles.");
            }

            var cuentaConMismoUsuario =
                await userManager.FindByNameAsync(usuario);

            if (cuentaConMismoUsuario is not null &&
                cuentaConMismoUsuario.Id != cuenta.Id)
            {
                return ResultadoOperacion.Fallido(
                    "El nombre de usuario ya está registrado.");
            }

            if (correo is not null && await context.Users.AnyAsync(u => u.Id != cuenta.Id && u.NormalizedEmail == userManager.NormalizeEmail(correo)))
                return ResultadoOperacion.Fallido("El correo electrónico ya está registrado.");

            var correoCambio = !string.Equals(cuenta.Email, correo, StringComparison.Ordinal);
            var rolesActuales =
                await userManager.GetRolesAsync(cuenta);

            var eraAdministrador = rolesActuales.Contains(
                RolesSistema.Administrador,
                StringComparer.OrdinalIgnoreCase);

            var conservaAdministrador = rolesSeleccionados.Any(
                r => r.NormalizedName ==
                    nombreAdministradorNormalizado);

            if (cuenta.Activo &&
                eraAdministrador &&
                !conservaAdministrador)
            {
                var existeOtroAdministradorActivo = await (
                    from otraCuenta in context.Users
                    join asignacion in context.UserRoles
                        on otraCuenta.Id equals asignacion.UserId
                    join rol in context.Roles
                        on asignacion.RoleId equals rol.Id
                    where otraCuenta.Activo
                        && otraCuenta.Id != cuenta.Id
                        && rol.NormalizedName ==
                            nombreAdministradorNormalizado
                    select otraCuenta.Id
                ).AnyAsync();

                if (!existeOtroAdministradorActivo)
                {
                    return ResultadoOperacion.Fallido(
                        "No se puede quitar el rol Administrador " +
                        "al último administrador activo.");
                }
            }

            var nombresRolesNuevos = rolesSeleccionados
                .Select(r => r.Name!)
                .ToArray();

            var rolesPorQuitar = rolesActuales
                .Except(
                    nombresRolesNuevos,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var rolesPorAgregar = nombresRolesNuevos
                .Except(
                    rolesActuales,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var datosCambiaron =
                cuenta.Nombre != nombre ||
                cuenta.UserName != usuario || correoCambio;

            if (!datosCambiaron &&
                rolesPorQuitar.Length == 0 &&
                rolesPorAgregar.Length == 0)
            {
                return ResultadoOperacion.Correcto();
            }

            cuenta.Nombre = nombre;
            cuenta.UserName = usuario;
            cuenta.Email = correo;
            if (correoCambio) cuenta.EmailConfirmed = false;

            var resultadoDatos = await userManager.UpdateAsync(cuenta);

            if (!resultadoDatos.Succeeded)
            {
                return ConvertirErrores(resultadoDatos);
            }

            if (rolesPorQuitar.Length > 0)
            {
                var resultadoQuitar =
                    await userManager.RemoveFromRolesAsync(
                        cuenta,
                        rolesPorQuitar);

                if (!resultadoQuitar.Succeeded)
                {
                    return ConvertirErrores(resultadoQuitar);
                }
            }

            if (rolesPorAgregar.Length > 0)
            {
                var resultadoAgregar =
                    await userManager.AddToRolesAsync(
                        cuenta,
                        rolesPorAgregar);

                if (!resultadoAgregar.Succeeded)
                {
                    return ConvertirErrores(resultadoAgregar);
                }
            }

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
                Accion = "EdicionUsuario",
                EntidadAfectada = "Usuario",
                RegistroAfectadoId = cuenta.Id,
                Descripcion =
                    "Se actualizaron los datos o los roles de la cuenta."
            });

            await context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return ResultadoOperacion.Correcto();
        }

        private static ResultadoOperacion ConvertirErrores(
            IdentityResult resultado)
        {
            return ResultadoOperacion.Fallido(
                resultado.Errors
                    .Select(e => e.Description)
                    .ToArray());
        }
    }
}