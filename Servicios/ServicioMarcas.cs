using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Catalogos;
namespace SistemaInventario.Servicios;
public sealed class ServicioMarcas(ApplicationDbContext db, VersionRegistro versiones, OperacionInventario operacion)
{
    private static object Datos(Marca e) => new { e.Nombre, e.Activo };
    private MarcaViewModel Convertir(Marca e) => new()
    {
        Id = e.MarcaId, Nombre = e.Nombre, Activo = e.Activo,
        Version = versiones.Crear("Marca", e.MarcaId, Datos(e))
    };
    public async Task<List<MarcaViewModel>> ConsultarAsync() =>
        (await db.Marcas.AsNoTracking().OrderBy(e => e.Nombre).ToListAsync()).Select(Convertir).ToList();
    public async Task<MarcaViewModel?> ObtenerAsync(int id)
    {
        var e = await db.Marcas.AsNoTracking().SingleOrDefaultAsync(e => e.MarcaId == id);
        return e is null ? null : Convertir(e);
    }
    public async Task GuardarAsync(MarcaViewModel m, ClaimsPrincipal actor)
    {
        m.Nombre = m.Nombre?.Trim() ?? "";
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarMarcas, async () =>
        {
            var nuevo = m.Id == 0;
            var e = nuevo ? new Marca() : await db.Marcas.SingleOrDefaultAsync(e => e.MarcaId == m.Id)
                ?? throw new ReglaNegocioException("El registro no existe.");
            if (!nuevo) versiones.Verificar(m.Version, "Marca", m.Id, Datos(e));
            if (await db.Marcas.AnyAsync(e => e.Nombre == m.Nombre && e.MarcaId != m.Id))
                throw new ReglaNegocioException("Ya existe un registro con ese nombre.");
            e.Nombre = m.Nombre;
            if (nuevo) db.Marcas.Add(e);
            await db.SaveChangesAsync();
            operacion.Auditar(actor, nuevo ? "CreacionMarca" : "ModificacionMarca",
                "Marca", e.MarcaId, "Se guardaron los datos del registro.");
        });
    }
    public async Task CambiarEstadoAsync(EstadoRegistroViewModel m, ClaimsPrincipal actor)
    {
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarMarcas, async () =>
        {
            var e = await db.Marcas.SingleOrDefaultAsync(e => e.MarcaId == m.Id)
                ?? throw new ReglaNegocioException("El registro no existe.");
            versiones.Verificar(m.Version, "Marca", m.Id, Datos(e));
            if (e.Activo == m.Activo!.Value) throw new ReglaNegocioException("El registro ya tiene ese estado.");
            e.Activo = m.Activo.Value;
            operacion.Auditar(actor, e.Activo ? "ActivacionMarca" : "DesactivacionMarca",
                "Marca", e.MarcaId, e.Activo ? "Se activó el registro." : "Se desactivó el registro.");
        });
    }
}
