using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SistemaInventario.Data;
using SistemaInventario.Models;
namespace SistemaInventario.Servicios.Infraestructura;
public sealed class OperacionInventario(ApplicationDbContext db, IAuthorizationService autorizacion)
{
    // Los movimientos usan ReadCommitted con bloqueos explícitos (UPDLOCK/HOLDLOCK y sp_getapplock)
    // para evitar los interbloqueos por rangos de Serializable. El resto conserva Serializable.
    public async Task EjecutarAsync(ClaimsPrincipal actor, string permiso, Func<Task> accion,
        IsolationLevel aislamiento = IsolationLevel.Serializable)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(aislamiento);
        if (!(await autorizacion.AuthorizeAsync(actor, permiso)).Succeeded)
            throw new ReglaNegocioException("No tiene autorización para realizar esta operación.");
        await accion();
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();
    }
    public void Auditar(ClaimsPrincipal actor, string accion, string entidad, object id, string descripcion)
    {
        var responsable = actor.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new ReglaNegocioException("No se pudo identificar al usuario responsable.");
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            UsuarioId = responsable, FechaHora = DateTime.UtcNow, Accion = accion,
            EntidadAfectada = entidad, RegistroAfectadoId = id.ToString()!, Descripcion = descripcion
        });
    }
    public static void Validar(object modelo)
    {
        var errores = new List<ValidationResult>();
        if (!Validator.TryValidateObject(modelo, new ValidationContext(modelo), errores, true))
            throw new ReglaNegocioException(string.Join(" ", errores.Select(e => e.ErrorMessage)));
    }
    public static string? Opcional(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
