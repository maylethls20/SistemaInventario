using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Auditoria;
namespace SistemaInventario.Servicios;
public sealed class ServicioAuditoria(ApplicationDbContext db)
{
    public async Task ConsultarAsync(AuditoriaViewModel m)
    {
        OperacionInventario.Validar(m);
        var q = db.RegistrosAuditoria.AsNoTracking().AsQueryable();
        // Costa Rica usa UTC-6 todo el año. Los límites incluyen el día final completo.
        if (m.Desde.HasValue)
        {
            var desdeUtc = m.Desde.Value.ToDateTime(TimeOnly.MinValue).AddHours(6);
            q = q.Where(a => a.FechaHora >= desdeUtc);
        }
        if (m.Hasta.HasValue)
        {
            var hastaUtc = m.Hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(6);
            q = q.Where(a => a.FechaHora < hastaUtc);
        }
        if (!string.IsNullOrEmpty(m.ResponsableId)) q = q.Where(a => a.UsuarioId == m.ResponsableId);
        if (!string.IsNullOrEmpty(m.Accion)) q = q.Where(a => a.Accion == m.Accion);
        m.Total = await q.CountAsync(); m.Pagina = Math.Min(m.Pagina, m.Paginas);
        m.Filas = await q.OrderByDescending(a => a.FechaHora).ThenByDescending(a => a.AuditoriaId)
            .Skip((m.Pagina - 1) * 50).Take(50)
            .Select(a => new FilaAuditoria(a.AuditoriaId, a.FechaHora, a.Usuario.UserName ?? "",
                a.Accion, a.EntidadAfectada, a.RegistroAfectadoId, a.Descripcion)).ToListAsync();
    }
    public async Task OpcionesAsync(AuditoriaViewModel m)
    {
        m.Responsables = await db.Users.AsNoTracking().OrderBy(u => u.UserName)
            .Select(u => new SelectListItem(u.UserName, u.Id)).ToListAsync();
        m.Acciones = await db.RegistrosAuditoria.Select(a => a.Accion).Distinct().OrderBy(a => a)
            .Select(a => new SelectListItem(a, a)).ToListAsync();
    }
}
