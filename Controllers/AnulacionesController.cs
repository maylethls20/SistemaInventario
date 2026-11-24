using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Controllers;

// Exclusivo del Administrador: ManejadorPermiso exige el rol Administrador para este permiso.
[Authorize(Policy = PermisosSistema.AnularMovimientos)]
public class AnulacionesController(ServicioAnulaciones servicio, ILogger<AnulacionesController> logger) : ControladorMovimientos
{
    [HttpGet]
    public async Task<IActionResult> Index(FiltroAnulacionesViewModel f)
    {
        if (!ModelState.IsValid) { f.Numero = null; f.Tipo = null; f.Pagina = 1; }
        try
        {
            await servicio.ConsultarAsync(f);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar los movimientos anulables.");
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            ViewData["ErrorConsulta"] = "No fue posible cargar los movimientos. Vuelva a intentarlo.";
        }
        return View(f);
    }

    [HttpGet]
    public async Task<IActionResult> Anular(int id)
    {
        var m = await servicio.ObtenerAsync(id);
        if (m is null) return NotFound();
        m.ClaveOperacion = Guid.NewGuid();
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(AnulacionViewModel m)
    {
        if (ModelState.IsValid)
        {
            var id = await IntentarRegistrarAsync(() => servicio.AnularAsync(m, User), logger);
            if (id is not null)
            {
                if (id > 0) TempData["Exito"] = $"Movimiento N.º {m.MovimientoId} anulado mediante la anulación N.º {id}. Las existencias fueron actualizadas.";
                return RedirectToAction(nameof(Index));
            }
        }
        var actual = await servicio.ObtenerAsync(m.MovimientoId);
        if (actual is null) return NotFound();
        actual.Motivo = m.Motivo;
        actual.ClaveOperacion = m.ClaveOperacion;
        return View(actual);
    }
}
