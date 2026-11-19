using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Servicios.Infraestructura;
namespace SistemaInventario.Controllers;
public abstract class ControladorInventario : Controller
{
    protected async Task<bool> IntentarAsync(Func<Task> accion, ILogger logger)
    {
        try { await accion(); return true; }
        catch (ReglaNegocioException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo completar la operación de inventario.");
            ModelState.AddModelError(string.Empty, "No fue posible guardar. Actualice el listado y vuelva a intentarlo.");
        }
        return false;
    }
    protected void ErrorEnListado() => TempData["Error"] = string.Join(" ",
        ModelState.Values.SelectMany(v => v.Errors).Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Solicitud inválida." : e.ErrorMessage));
}
