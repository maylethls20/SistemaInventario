using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Roles;
namespace SistemaInventario.Servicios;

public sealed class ServicioRoles(ApplicationDbContext db, RoleManager<ApplicationRole> manager,
    VersionRegistro versiones, OperacionInventario operacion)
{
    private static bool EsAdmin(ApplicationRole r) => r.NormalizedName == "ADMINISTRADOR";
    private static object Datos(ApplicationRole r, IEnumerable<int> ids) =>
        new { r.Name, r.Descripcion, r.ConcurrencyStamp, Permisos = ids.Order().ToArray() };
    public async Task<List<RolViewModel>> ConsultarAsync()
    {
        var roles = await db.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
        var cantidades = await db.UserRoles.GroupBy(r => r.RoleId)
            .Select(g => new { Id = g.Key, Cantidad = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.Cantidad);
        return roles.Select(r => new RolViewModel
        {
            Id = r.Id, Nombre = r.Name ?? "", Descripcion = r.Descripcion,
            EsAdministrador = EsAdmin(r), UsuariosAsignados = cantidades.GetValueOrDefault(r.Id)
        }).ToList();
    }
    public async Task<RolViewModel?> ObtenerAsync(string id)
    {
        var r = await db.Roles.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id);
        if (r is null) return null;
        var ids = await db.RolesPermisos.Where(p => p.RolId == id).Select(p => p.PermisoId).ToListAsync();
        return new RolViewModel
        {
            Id = r.Id, Nombre = r.Name ?? "", Descripcion = r.Descripcion,
            EsAdministrador = EsAdmin(r), PermisosSeleccionados = ids,
            UsuariosAsignados = await db.UserRoles.CountAsync(u => u.RoleId == id),
            Version = versiones.Crear("Rol", id, Datos(r, ids))
        };
    }
    public async Task CargarOpcionesAsync(RolViewModel m)
    {
        m.EsAdministrador = !string.IsNullOrEmpty(m.Id) &&
            await db.Roles.AnyAsync(r => r.Id == m.Id && r.NormalizedName == "ADMINISTRADOR");
        m.PermisosDisponibles = (await db.Permisos.AsNoTracking().OrderBy(p => p.Codigo).ToListAsync())
            .Select(p => new OpcionPermiso(p.PermisoId, p.Codigo, p.Descripcion,
                PermisosReservados.SoloAdministrador(p.Codigo))).ToList();
    }
    public async Task GuardarAsync(RolViewModel m, ClaimsPrincipal actor)
    {
        m.Nombre = m.Nombre?.Trim() ?? "";
        m.Descripcion = OperacionInventario.Opcional(m.Descripcion);
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarRoles, async () =>
        {
            var nuevo = string.IsNullOrEmpty(m.Id);
            var r = nuevo ? new ApplicationRole() : await db.Roles.SingleOrDefaultAsync(r => r.Id == m.Id)
                ?? throw new ReglaNegocioException("El rol no existe.");
            var actuales = nuevo ? new List<RolPermiso>() : await db.RolesPermisos.Where(p => p.RolId == r.Id).ToListAsync();
            if (!nuevo) versiones.Verificar(m.Version, "Rol", r.Id, Datos(r, actuales.Select(p => p.PermisoId)));
            var admin = !nuevo && EsAdmin(r);
            if (admin && m.Nombre != RolesSistema.Administrador)
                throw new ReglaNegocioException("El nombre del rol Administrador no se puede cambiar.");
            var duplicado = await manager.FindByNameAsync(m.Nombre);
            if (duplicado is not null && duplicado.Id != r.Id)
                throw new ReglaNegocioException("Ya existe un rol con ese nombre.");
            var catalogo = await db.Permisos.ToListAsync();
            var ids = (m.PermisosSeleccionados ?? new()).Distinct().ToArray();
            if (admin)
            {
                if (!ids.Order().SequenceEqual(catalogo.Select(p => p.PermisoId).Order()))
                    throw new ReglaNegocioException("Administrador debe conservar todos los permisos.");
            }
            else if (catalogo.Any(p => ids.Contains(p.PermisoId) && PermisosReservados.SoloAdministrador(p.Codigo)))
                throw new ReglaNegocioException("Esos permisos están reservados para Administrador.");
            if (ids.Any(id => !catalogo.Any(p => p.PermisoId == id)))
                throw new ReglaNegocioException("Uno o más permisos no existen.");
            r.Name = m.Nombre;
            r.Descripcion = m.Descripcion;
            var resultado = nuevo ? await manager.CreateAsync(r) : await manager.UpdateAsync(r);
            if (!resultado.Succeeded) throw new ReglaNegocioException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
            db.RolesPermisos.RemoveRange(actuales.Where(p => !ids.Contains(p.PermisoId)));
            foreach (var id in ids.Where(id => !actuales.Any(p => p.PermisoId == id)))
                db.RolesPermisos.Add(new RolPermiso { RolId = r.Id, PermisoId = id });
            operacion.Auditar(actor, nuevo ? "CreacionRol" : "ModificacionRol", "Rol", r.Id,
                "Se guardaron el nombre, la descripción y los permisos del rol.");
        });
    }
    public async Task EliminarAsync(EliminarRolViewModel m, ClaimsPrincipal actor)
    {
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarRoles, async () =>
        {
            var r = await db.Roles.SingleOrDefaultAsync(r => r.Id == m.Id)
                ?? throw new ReglaNegocioException("El rol no existe.");
            var ids = await db.RolesPermisos.Where(p => p.RolId == r.Id).Select(p => p.PermisoId).ToListAsync();
            versiones.Verificar(m.Version, "Rol", r.Id, Datos(r, ids));
            if (EsAdmin(r)) throw new ReglaNegocioException("El rol Administrador no se puede eliminar.");
            if (await db.UserRoles.AnyAsync(u => u.RoleId == r.Id))
                throw new ReglaNegocioException("No se puede eliminar un rol asignado a usuarios, aunque estén inactivos.");
            var resultado = await manager.DeleteAsync(r);
            if (!resultado.Succeeded) throw new ReglaNegocioException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
            operacion.Auditar(actor, "EliminacionRol", "Rol", r.Id, $"Se eliminó el rol {r.Name}.");
        });
    }
}
