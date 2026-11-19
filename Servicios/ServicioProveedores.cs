using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Catalogos;
namespace SistemaInventario.Servicios;
public sealed class ServicioProveedores(ApplicationDbContext db, VersionRegistro versiones, OperacionInventario operacion)
{
    private static object Datos(Proveedor e) => new { e.Identificacion, e.Nombre, e.Telefono, e.Correo, e.Activo };
    private ProveedorViewModel Convertir(Proveedor e) => new()
    {
        Id = e.ProveedorId, Identificacion = e.Identificacion, Nombre = e.Nombre, Telefono = e.Telefono, Correo = e.Correo, Activo = e.Activo,
        Version = versiones.Crear("Proveedor", e.ProveedorId, Datos(e))
    };
    public async Task<List<ProveedorViewModel>> ConsultarAsync() =>
        (await db.Proveedores.AsNoTracking().OrderBy(e => e.Nombre).ToListAsync()).Select(Convertir).ToList();
    public async Task<ProveedorViewModel?> ObtenerAsync(int id)
    {
        var e = await db.Proveedores.AsNoTracking().SingleOrDefaultAsync(e => e.ProveedorId == id);
        return e is null ? null : Convertir(e);
    }
    public async Task GuardarAsync(ProveedorViewModel m, ClaimsPrincipal actor)
    {
        m.Identificacion = m.Identificacion?.Trim() ?? "";
        m.Nombre = m.Nombre?.Trim() ?? "";
        m.Telefono = OperacionInventario.Opcional(m.Telefono);
        m.Correo = OperacionInventario.Opcional(m.Correo);
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarProveedores, async () =>
        {
            var nuevo = m.Id == 0;
            var e = nuevo ? new Proveedor() : await db.Proveedores.SingleOrDefaultAsync(e => e.ProveedorId == m.Id)
                ?? throw new ReglaNegocioException("El registro no existe.");
            if (!nuevo) versiones.Verificar(m.Version, "Proveedor", m.Id, Datos(e));
            if (await db.Proveedores.AnyAsync(e => e.Identificacion == m.Identificacion && e.ProveedorId != m.Id))
                throw new ReglaNegocioException("Ya existe un registro con ese número de identificación.");
            e.Identificacion = m.Identificacion;
            e.Nombre = m.Nombre;
            e.Telefono = m.Telefono;
            e.Correo = m.Correo;
            if (nuevo) db.Proveedores.Add(e);
            await db.SaveChangesAsync();
            operacion.Auditar(actor, nuevo ? "CreacionProveedor" : "ModificacionProveedor",
                "Proveedor", e.ProveedorId, "Se guardaron los datos del registro.");
        });
    }
    public async Task CambiarEstadoAsync(EstadoRegistroViewModel m, ClaimsPrincipal actor)
    {
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarProveedores, async () =>
        {
            var e = await db.Proveedores.SingleOrDefaultAsync(e => e.ProveedorId == m.Id)
                ?? throw new ReglaNegocioException("El registro no existe.");
            versiones.Verificar(m.Version, "Proveedor", m.Id, Datos(e));
            if (e.Activo == m.Activo!.Value) throw new ReglaNegocioException("El registro ya tiene ese estado.");
            e.Activo = m.Activo.Value;
            operacion.Auditar(actor, e.Activo ? "ActivacionProveedor" : "DesactivacionProveedor",
                "Proveedor", e.ProveedorId, e.Activo ? "Se activó el registro." : "Se desactivó el registro.");
        });
    }
}
