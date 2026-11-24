using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Controllers;

// Exclusivo del Administrador: ManejadorPermiso exige el rol Administrador para este permiso.
[Authorize(Policy = PermisosSistema.RegistrarAjustes)]
public class AjustesController(ServicioAjustes servicio, ILogger<AjustesController> logger) : ControladorMovimientos
{
    [HttpGet]
    public async Task<IActionResult> Registrar()
    {
        var m = new AjusteViewModel { ClaveOperacion = Guid.NewGuid() };
        await servicio.CargarOpcionesAsync(m);
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(AjusteViewModel m)
    {
        if (ModelState.IsValid)
        {
            var id = await IntentarRegistrarAsync(() => servicio.RegistrarAsync(m, User), logger);
            if (id is not null)
            {
                if (id > 0) TempData["Exito"] = $"Ajuste N.º {id} registrado correctamente. Las existencias fueron actualizadas.";
                return RedirectToAction(nameof(Registrar));
            }
        }
        await servicio.CargarOpcionesAsync(m);
        return View(m);
    }
}
