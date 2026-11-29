using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;

namespace SistemaInventario.Data.Inicializacion
{
    public class InicializadorSeguridad(
        ApplicationDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        public async Task InicializarAsync()
        {
            await using var transaccion =
                await context.Database.BeginTransactionAsync();

            await CrearPermisosAsync();
            await CrearRolesAsync();

            await transaccion.CommitAsync();
        }

        private async Task CrearPermisosAsync()
        {
            var codigosExistentes = await context.Permisos
                .Select(p => p.Codigo)
                .ToListAsync();

            var codigosRegistrados = codigosExistentes
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var permiso in CatalogoPermisos.Todos)
            {
                if (codigosRegistrados.Add(permiso.Codigo))
                {
                    context.Permisos.Add(new Permiso
                    {
                        Codigo = permiso.Codigo,
                        Descripcion = permiso.Descripcion
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        private async Task CrearRolesAsync()
        {
            var primeraInicializacion = !await context.Roles.AnyAsync();
            var rolesIniciales = new[]
            {
                (Nombre: RolesSistema.Administrador,
                 Descripcion: "Administración completa del sistema."),

                (Nombre: RolesSistema.EncargadoInventario,
                 Descripcion: "Operación y consulta del inventario."),

                (Nombre: RolesSistema.Consulta,
                 Descripcion: "Consulta de información del inventario.")
            };

            var permisosPorCodigo = await context.Permisos
                .ToDictionaryAsync(
                    p => p.Codigo,
                    p => p.PermisoId,
                    StringComparer.OrdinalIgnoreCase);

            foreach (var datosRol in rolesIniciales)
            {
                var rol = await roleManager.FindByNameAsync(datosRol.Nombre);
                // No recrear los roles iniciales que un administrador renombró o eliminó.
                if (rol is null && !primeraInicializacion && datosRol.Nombre != RolesSistema.Administrador)
                    continue;
                var esNuevo = rol is null;

                if (rol is null)
                {
                    rol = new ApplicationRole
                    {
                        Name = datosRol.Nombre,
                        Descripcion = datosRol.Descripcion
                    };

                    var resultado = await roleManager.CreateAsync(rol);

                    if (!resultado.Succeeded)
                    {
                        var errores = string.Join(
                            "; ",
                            resultado.Errors.Select(e => e.Description));

                        throw new InvalidOperationException(
                            $"No se pudo crear el rol {datosRol.Nombre}: {errores}");
                    }
                }

                if (!esNuevo &&
                    datosRol.Nombre != RolesSistema.Administrador)
                {
                    continue;
                }

                var permisosAsignados = await context.RolesPermisos
                    .Where(rp => rp.RolId == rol.Id)
                    .Select(rp => rp.PermisoId)
                    .ToListAsync();

                var idsAsignados = permisosAsignados.ToHashSet();

                foreach (var codigo in
                    PermisosInicialesRoles.ObtenerPermisos(datosRol.Nombre))
                {
                    var permisoId = permisosPorCodigo[codigo];

                    if (idsAsignados.Add(permisoId))
                    {
                        context.RolesPermisos.Add(new RolPermiso
                        {
                            RolId = rol.Id,
                            PermisoId = permisoId
                        });
                    }
                }
            }

            await context.SaveChangesAsync();
        }
    }
}