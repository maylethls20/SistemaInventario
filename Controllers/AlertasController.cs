using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels.Productos;
namespace SistemaInventario.Controllers;
[Authorize(Policy = PermisosSistema.ConsultarAlertas)]
public class AlertasController(ServicioProductos servicio, ILogger<AlertasController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try { return View(await servicio.AlertasAsync()); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar alertas."); Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible cargar las alertas.";
            return View(new List<FilaProducto>());
        }
    }
}
