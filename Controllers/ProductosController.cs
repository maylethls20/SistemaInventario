using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels.Catalogos;
using SistemaInventario.ViewModels.Productos;
namespace SistemaInventario.Controllers;
[Authorize]
public class ProductosController(ServicioProductos servicio, ILogger<ProductosController> logger) : ControladorInventario
{
    [HttpGet, Authorize(Policy = PermisosSistema.ConsultarProductos)]
    public async Task<IActionResult> Index(FiltroProductosViewModel f)
    {
        if (!ModelState.IsValid) ViewData["ErrorConsulta"] = "Revise los filtros de búsqueda.";
        try
        {
            if (ModelState.IsValid) f.Resultado = await servicio.ConsultarAsync(f);
            await servicio.CargarFiltrosAsync(f);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al buscar productos."); Response.StatusCode = 500;
            ViewData["ErrorConsulta"] = "No fue posible buscar los productos. Inténtelo nuevamente.";
        }
        return View(f);
    }
    [HttpGet, Authorize(Policy = PermisosSistema.ConsultarProductos)]
    public async Task<IActionResult> Buscar(FiltroProductosViewModel f)
    {
        if (!ModelState.IsValid) return BadRequest("Revise los filtros de búsqueda.");
        try { return PartialView("_Resultados", await servicio.ConsultarAsync(f)); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al buscar productos con Ajax.");
            return StatusCode(500, "No fue posible buscar los productos. Inténtelo nuevamente.");
        }
    }
    [HttpGet, Authorize(Policy = PermisosSistema.ConsultarProductos)]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Imagen(int id)
    {
        var imagen = await servicio.ObtenerImagenAsync(id);
        if (imagen is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(imagen.Contenido, imagen.TipoContenido);
    }
    [HttpGet, Authorize(Policy = PermisosSistema.AdministrarProductos)]
    public async Task<IActionResult> Crear()
    {
        var m = new ProductoViewModel { CostoReferencia = 0, PrecioVenta = 0 };
        await servicio.CargarOpcionesAsync(m); return View("Formulario", m);
    }
    [HttpGet, Authorize(Policy = PermisosSistema.AdministrarProductos)]
    public async Task<IActionResult> Editar(int id)
    {
        var m = await servicio.ObtenerAsync(id);
        if (m is null) return NotFound();
        await servicio.CargarOpcionesAsync(m); return View("Formulario", m);
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = PermisosSistema.AdministrarProductos)]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Guardar(ProductoViewModel m)
    {
        if (ModelState.IsValid && await IntentarAsync(() => servicio.GuardarAsync(m, User), logger))
        {
            TempData["Exito"] = "Producto guardado correctamente."; return RedirectToAction(nameof(Index));
        }
        await servicio.CargarOpcionesAsync(m); return View("Formulario", m);
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = PermisosSistema.AdministrarProductos)]
    public async Task<IActionResult> CambiarEstado(EstadoRegistroViewModel m)
    {
        if (ModelState.IsValid && await IntentarAsync(() => servicio.CambiarEstadoAsync(m, User), logger))
            TempData["Exito"] = "Estado actualizado correctamente.";
        else ErrorEnListado();
        return RedirectToAction(nameof(Index));
    }
    [HttpGet, Authorize(Policy = PermisosSistema.ConfigurarMinimos)]
    public async Task<IActionResult> Minimo(int id)
    {
        var m = await servicio.ObtenerMinimoAsync(id);
        return m is null ? NotFound() : View(m);
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Policy = PermisosSistema.ConfigurarMinimos)]
    public async Task<IActionResult> Minimo(MinimoViewModel m)
    {
        if (ModelState.IsValid && await IntentarAsync(() => servicio.GuardarMinimoAsync(m, User), logger))
        {
            TempData["Exito"] = "Mínimo actualizado sin modificar las existencias actuales.";
            return RedirectToAction(nameof(Index));
        }
        m.Nombre = (await servicio.ObtenerMinimoAsync(m.Id))?.Nombre ?? "Producto";
        return View(m);
    }
}
