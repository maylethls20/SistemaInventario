using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Consultas;

namespace SistemaInventario.Controllers;

[Authorize(Policy = PermisosSistema.ConsultarCompras)]
public sealed class ComprasController(ServicioConsultasMovimientos servicio, ILogger<ComprasController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ConsultaComprasViewModel m)
    {
        try
        {
            m.Proveedores = await servicio.ProveedoresAsync();
            if (ModelState.IsValid) await servicio.ComprasAsync(m);
        }
        catch (ReglaNegocioException ex)
        {
            ModelState.AddModelError("", ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar compras.");
            Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible cargar la consulta. Inténtelo nuevamente.";
        }
        return View(m);
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        if (id <= 0) return NotFound();
        try
        {
            var modelo = await servicio.CompraAsync(id);
            return modelo is null ? NotFound() : View(modelo);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar el detalle de compra {CompraId}.", id);
            Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible cargar la compra. Inténtelo nuevamente.";
            return View();
        }
    }
}
