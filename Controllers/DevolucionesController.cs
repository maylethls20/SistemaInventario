using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Controllers;

[Authorize(Policy = PermisosSistema.RegistrarDevoluciones)]
public class DevolucionesController(ServicioDevoluciones servicio, ILogger<DevolucionesController> logger) : ControladorMovimientos
{
    [HttpGet]
    public async Task<IActionResult> Index(FiltroComprasViewModel f)
    {
        if (!ModelState.IsValid) { f.Buscar = null; f.Pagina = 1; }
        try
        {
            await servicio.ConsultarComprasAsync(f);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar las compras para devolución.");
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            ViewData["ErrorConsulta"] = "No fue posible cargar las compras. Vuelva a intentarlo.";
        }
        return View(f);
    }

    [HttpGet]
    public async Task<IActionResult> Registrar(int id)
    {
        var m = await servicio.ObtenerFormularioAsync(id);
        if (m is null)
        {
            TempData["Error"] = "La compra no existe o está anulada; no admite devoluciones.";
            return RedirectToAction(nameof(Index));
        }
        m.ClaveOperacion = Guid.NewGuid();
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(DevolucionViewModel m)
    {
        if (ModelState.IsValid)
        {
            var id = await IntentarRegistrarAsync(() => servicio.RegistrarAsync(m, User), logger);
            if (id is not null)
            {
                if (id > 0) TempData["Exito"] = $"Devolución N.º {id} de la compra N.º {m.CompraId} registrada correctamente.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Volver a mostrar los datos actuales de la compra conservando lo que el usuario escribió.
        var actual = await servicio.ObtenerFormularioAsync(m.CompraId);
        if (actual is null)
        {
            TempData["Error"] = "La compra no existe o fue anulada; no admite devoluciones.";
            return RedirectToAction(nameof(Index));
        }
        var cantidades = (m.Lineas ?? new())
            .GroupBy(l => l.ProductoId)
            .ToDictionary(g => g.Key, g => g.First().Cantidad);
        foreach (var linea in actual.Lineas)
            linea.Cantidad = cantidades.GetValueOrDefault(linea.ProductoId);
        actual.Motivo = m.Motivo;
        actual.ClaveOperacion = m.ClaveOperacion;
        return View(actual);
    }
}
