using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels.Catalogos;
namespace SistemaInventario.Controllers;
[Authorize(Policy = PermisosSistema.AdministrarMarcas)]
public class MarcasController(ServicioMarcas servicio, ILogger<MarcasController> logger) : ControladorInventario
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try { return View(await servicio.ConsultarAsync()); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar Marcas.");
            Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible cargar los registros. Vuelva a intentarlo.";
            return View(new List<MarcaViewModel>());
        }
    }
    [HttpGet]
    public IActionResult Crear() => View("Formulario", new MarcaViewModel());
    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var m = await servicio.ObtenerAsync(id);
        return m is null ? NotFound() : View("Formulario", m);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(MarcaViewModel m)
    {
        if (ModelState.IsValid && await IntentarAsync(() => servicio.GuardarAsync(m, User), logger))
        {
            TempData["Exito"] = "Registro guardado correctamente.";
            return RedirectToAction(nameof(Index));
        }
        return View("Formulario", m);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(EstadoRegistroViewModel m)
    {
        if (ModelState.IsValid && await IntentarAsync(() => servicio.CambiarEstadoAsync(m, User), logger))
            TempData["Exito"] = "Estado actualizado correctamente.";
        else ErrorEnListado();
        return RedirectToAction(nameof(Index));
    }
}
