using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels;

namespace SistemaInventario.Controllers;

[AllowAnonymous]
[EnableRateLimiting("recuperacion")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RecuperacionController(ServicioRecuperacionCuenta servicio, ILogger<RecuperacionController> logger) : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!servicio.Habilitada) context.Result = NotFound();
        base.OnActionExecuting(context);
    }

    [HttpGet]
    public IActionResult Solicitar() => View(new SolicitarEnlaceCuentaViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Solicitar(SolicitarEnlaceCuentaViewModel modelo) => await SolicitarEnlaceAsync(modelo, false);

    [HttpGet]
    public IActionResult SolicitarConfirmacion() => View("Solicitar", new SolicitarEnlaceCuentaViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SolicitarConfirmacion(SolicitarEnlaceCuentaViewModel modelo) => await SolicitarEnlaceAsync(modelo, true);

    private async Task<IActionResult> SolicitarEnlaceAsync(SolicitarEnlaceCuentaViewModel modelo, bool confirmar)
    {
        if (!ModelState.IsValid) return View("Solicitar", modelo);
        try { await servicio.SolicitarAsync(modelo.Correo, confirmar); }
        catch (Exception)
        {
            logger.LogWarning("No fue posible procesar una solicitud de enlace de cuenta.");
        }
        // Misma pantalla y estado HTTP para cuentas existentes, inexistentes, inactivas y sin confirmar.
        ViewData["Mensaje"] = ServicioRecuperacionCuenta.RespuestaSolicitud;
        return View("Resultado");
    }

    [HttpGet]
    public IActionResult ConfirmarCorreo(EnlaceCuentaViewModel modelo) => View(modelo);

    [HttpPost, ValidateAntiForgeryToken, ActionName("ConfirmarCorreo")]
    public async Task<IActionResult> ConfirmarCorreoPost(EnlaceCuentaViewModel modelo)
    {
        if (!ModelState.IsValid) return View("ConfirmarCorreo", modelo);
        try
        {
            var resultado = await servicio.AplicarAsync(modelo.UsuarioId, modelo.Codigo, null, true);
            if (resultado.Succeeded)
            {
                ViewData["Mensaje"] = "Correo confirmado. Ya puede solicitar un enlace para recuperar su contraseña.";
                return View("Resultado");
            }
            foreach (var error in resultado.Errors) ModelState.AddModelError("", error.Description);
        }
        catch (Exception)
        {
            logger.LogWarning("No fue posible completar la confirmación de correo.");
            ModelState.AddModelError("", "No fue posible confirmar el correo. Inténtelo nuevamente.");
        }
        return View("ConfirmarCorreo", modelo);
    }

    [HttpGet]
    public IActionResult Restablecer(EnlaceCuentaViewModel modelo) => View(new RestablecerContrasenaViewModel { UsuarioId = modelo.UsuarioId, Codigo = modelo.Codigo });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Restablecer(RestablecerContrasenaViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var resultado = await servicio.AplicarAsync(modelo.UsuarioId, modelo.Codigo, modelo.Contrasena, false);
                if (resultado.Succeeded)
                {
                    ViewData["Mensaje"] = "Contraseña actualizada. Inicie sesión con su nueva contraseña.";
                    return View("Resultado");
                }
                foreach (var error in resultado.Errors) ModelState.AddModelError("", error.Description);
            }
            catch (Exception)
            {
                logger.LogWarning("No fue posible completar un restablecimiento de contraseña.");
                ModelState.AddModelError("", "No fue posible actualizar la contraseña. Inténtelo nuevamente.");
            }
        }
        var erroresClave = new[] { nameof(modelo.Contrasena), nameof(modelo.Confirmacion) }
            .SelectMany(campo => ModelState[campo]?.Errors.Select(e => e.ErrorMessage) ?? [])
            .Where(mensaje => !string.IsNullOrWhiteSpace(mensaje)).ToArray();
        modelo.Contrasena = modelo.Confirmacion = "";
        ModelState.Remove(nameof(modelo.Contrasena));
        ModelState.Remove(nameof(modelo.Confirmacion));
        foreach (var error in erroresClave) ModelState.AddModelError("", error);
        return View(modelo);
    }
}
