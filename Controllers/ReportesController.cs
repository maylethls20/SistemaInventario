using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Consultas;

namespace SistemaInventario.Controllers;

[Authorize(Policy = PermisosSistema.ConsultarReportes)]
public sealed class ReportesController(ServicioConsultasMovimientos servicio, ILogger<ReportesController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ReporteMovimientosViewModel m)
    {
        try
        {
            m.Productos = await servicio.ProductosAsync();
            if (Request.Query.Count == 0) { ModelState.Clear(); return View(m); }
            if (ModelState.IsValid) await servicio.ReporteAsync(m);
        }
        catch (ReglaNegocioException ex)
        {
            ModelState.AddModelError("", ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar reportes.");
            Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible cargar la consulta. Inténtelo nuevamente.";
        }
        return View(m);
    }
}
