using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels.Auditoria;
namespace SistemaInventario.Controllers;
[Authorize(Policy = PermisosSistema.ConsultarAuditoria)]
public class AuditoriaController(ServicioAuditoria servicio, ILogger<AuditoriaController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(AuditoriaViewModel m)
    {
        try
        {
            await servicio.OpcionesAsync(m);
            if (ModelState.IsValid) await servicio.ConsultarAsync(m);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar auditoría."); Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible consultar la auditoría. Inténtelo nuevamente.";
        }
        return View(m);
    }
}
