using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels.Roles;
namespace SistemaInventario.Controllers;
[Authorize(Policy = PermisosSistema.AdministrarRoles)]
public class RolesController(ServicioRoles servicio, ILogger<RolesController> logger) : ControladorInventario
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try { return View(await servicio.ConsultarAsync()); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al consultar roles."); Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible consultar los roles.";
            return View(new List<RolViewModel>());
        }
    }
    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        var m = new RolViewModel(); await servicio.CargarOpcionesAsync(m); return View("Formulario", m);
    }
    [HttpGet]
    public async Task<IActionResult> Editar(string id)
    {
        var m = await servicio.ObtenerAsync(id);
        if (m is null) return NotFound();
        await servicio.CargarOpcionesAsync(m); return View("Formulario", m);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(RolViewModel m)
    {
        if (ModelState.IsValid && await IntentarAsync(() => servicio.GuardarAsync(m, User), logger))
        {
            TempData["Exito"] = "Rol y permisos guardados correctamente."; return RedirectToAction(nameof(Index));
        }
        await servicio.CargarOpcionesAsync(m); return View("Formulario", m);
    }
    [HttpGet]
    public async Task<IActionResult> Eliminar(string id)
    {
        var m = await servicio.ObtenerAsync(id);
        return m is null ? NotFound() : View(m);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarEliminacion(EliminarRolViewModel m)
    {
        if (ModelState.IsValid && await IntentarAsync(() => servicio.EliminarAsync(m, User), logger))
            TempData["Exito"] = "Rol eliminado correctamente.";
        else ErrorEnListado();
        return RedirectToAction(nameof(Index));
    }
}
