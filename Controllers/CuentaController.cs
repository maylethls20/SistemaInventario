using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels;

namespace SistemaInventario.Controllers
{
    [Authorize]
    public class CuentaController(
        ServicioAutenticacion servicioAutenticacion) : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new LoginViewModel
            {
                ReturnUrl = returnUrl
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var ingresoCorrecto =
                await servicioAutenticacion.IniciarSesionAsync(
                    modelo.Usuario,
                    modelo.Contrasena);

            if (!ingresoCorrecto)
            {
                modelo.Contrasena = string.Empty;
                ModelState.Remove(nameof(LoginViewModel.Contrasena));

                ModelState.AddModelError(
                    string.Empty,
                    "No fue posible iniciar sesión");

                return View(modelo);
            }

            if (!string.IsNullOrEmpty(modelo.ReturnUrl) &&
    Url.IsLocalUrl(modelo.ReturnUrl))
            {
                return LocalRedirect(modelo.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await servicioAutenticacion.CerrarSesionAsync();

            return RedirectToAction(nameof(Login));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;

            return View();
        }
    }
}