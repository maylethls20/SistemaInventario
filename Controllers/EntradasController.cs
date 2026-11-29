using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Controllers;

[Authorize(Policy = PermisosSistema.RegistrarEntradas)]
public class EntradasController(ServicioEntradas servicio, ILogger<EntradasController> logger) : ControladorMovimientos
{
    [HttpGet]
    public async Task<IActionResult> Registrar(TipoMovimiento? tipo)
    {
        var m = new EntradaViewModel
        {
            ClaveOperacion = Guid.NewGuid(),
            Tipo = tipo == TipoMovimiento.InventarioInicial ? TipoMovimiento.InventarioInicial : TipoMovimiento.Compra,
            Lineas = [new LineaMovimientoViewModel()]
        };
        await servicio.CargarOpcionesAsync(m);
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(EntradaViewModel m)
    {
        if (ModelState.IsValid)
        {
            var id = await IntentarRegistrarAsync(() => servicio.RegistrarAsync(m, User), logger);
            if (id is not null)
            {
                if (id > 0)
                    TempData["Exito"] = $"{(m.Tipo == TipoMovimiento.InventarioInicial ? "Inventario inicial" : "Compra")} " +
                        $"N.º {id} registrada correctamente. Las existencias fueron actualizadas.";
                return RedirectToAction(nameof(Registrar), new { tipo = m.Tipo });
            }
        }
        if (m.Lineas.Count == 0) m.Lineas.Add(new LineaMovimientoViewModel());
        await servicio.CargarOpcionesAsync(m);
        return View(m);
    }
}
