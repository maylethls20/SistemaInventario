using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Catalogos;
namespace SistemaInventario.Servicios;
public sealed class ServicioCategorias(ApplicationDbContext db, VersionRegistro versiones, OperacionInventario operacion)
{
    private static object Datos(Categoria e) => new { e.Nombre, e.Descripcion, e.Activo };
    private CategoriaViewModel Convertir(Categoria e) => new()
    {
        Id = e.CategoriaId, Nombre = e.Nombre, Descripcion = e.Descripcion, Activo = e.Activo,
        Version = versiones.Crear("Categoria", e.CategoriaId, Datos(e))
    };
    public async Task<List<CategoriaViewModel>> ConsultarAsync() =>
        (await db.Categorias.AsNoTracking().OrderBy(e => e.Nombre).ToListAsync()).Select(Convertir).ToList();
    public async Task<CategoriaViewModel?> ObtenerAsync(int id)
    {
        var e = await db.Categorias.AsNoTracking().SingleOrDefaultAsync(e => e.CategoriaId == id);
        return e is null ? null : Convertir(e);
    }
    public async Task GuardarAsync(CategoriaViewModel m, ClaimsPrincipal actor)
    {
        m.Nombre = m.Nombre?.Trim() ?? "";
        m.Descripcion = OperacionInventario.Opcional(m.Descripcion);
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarCategorias, async () =>
        {
            var nuevo = m.Id == 0;
            var e = nuevo ? new Categoria() : await db.Categorias.SingleOrDefaultAsync(e => e.CategoriaId == m.Id)
                ?? throw new ReglaNegocioException("El registro no existe.");
            if (!nuevo) versiones.Verificar(m.Version, "Categoria", m.Id, Datos(e));
            if (await db.Categorias.AnyAsync(e => e.Nombre == m.Nombre && e.CategoriaId != m.Id))
                throw new ReglaNegocioException("Ya existe un registro con ese nombre.");
            e.Nombre = m.Nombre;
            e.Descripcion = m.Descripcion;
            if (nuevo) db.Categorias.Add(e);
            await db.SaveChangesAsync();
            operacion.Auditar(actor, nuevo ? "CreacionCategoria" : "ModificacionCategoria",
                "Categoria", e.CategoriaId, "Se guardaron los datos del registro.");
        });
    }
    public async Task CambiarEstadoAsync(EstadoRegistroViewModel m, ClaimsPrincipal actor)
    {
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarCategorias, async () =>
        {
            var e = await db.Categorias.SingleOrDefaultAsync(e => e.CategoriaId == m.Id)
                ?? throw new ReglaNegocioException("El registro no existe.");
            versiones.Verificar(m.Version, "Categoria", m.Id, Datos(e));
            if (e.Activo == m.Activo!.Value) throw new ReglaNegocioException("El registro ya tiene ese estado.");
            e.Activo = m.Activo.Value;
            operacion.Auditar(actor, e.Activo ? "ActivacionCategoria" : "DesactivacionCategoria",
                "Categoria", e.CategoriaId, e.Activo ? "Se activó el registro." : "Se desactivó el registro.");
        });
    }
}
