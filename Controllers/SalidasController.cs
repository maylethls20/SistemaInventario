using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Controllers;

[Authorize(Policy = PermisosSistema.RegistrarSalidas)]
public class SalidasController(ServicioSalidas servicio, ILogger<SalidasController> logger) : ControladorMovimientos
{
    [HttpGet]
    public async Task<IActionResult> Registrar()
    {
        var m = new SalidaViewModel { ClaveOperacion = Guid.NewGuid(), Lineas = [new LineaMovimientoViewModel()] };
        await servicio.CargarOpcionesAsync(m);
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(SalidaViewModel m)
    {
        if (ModelState.IsValid)
        {
            var id = await IntentarRegistrarAsync(() => servicio.RegistrarAsync(m, User), logger);
            if (id is not null)
            {
                if (id > 0) TempData["Exito"] = $"Salida N.º {id} registrada correctamente. Las existencias fueron actualizadas.";
                return RedirectToAction(nameof(Registrar));
            }
        }
        if (m.Lineas.Count == 0) m.Lineas.Add(new LineaMovimientoViewModel());
        await servicio.CargarOpcionesAsync(m);
        return View(m);
    }
}
