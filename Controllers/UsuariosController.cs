using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.ViewModels;

namespace SistemaInventario.Controllers
{
    [Authorize(Policy = PermisosSistema.AdministrarUsuarios)]
    public class UsuariosController(
        ServicioUsuarios servicioUsuarios,
        ILogger<UsuariosController> logger) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var usuarios = await servicioUsuarios.ConsultarAsync();

                return View(usuarios);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al consultar usuarios.");

                Response.StatusCode =
                    StatusCodes.Status500InternalServerError;

                ViewData["ErrorConsulta"] =
                    "No fue posible cargar los usuarios. Inténtelo nuevamente.";

                return View(new List<UsuarioListadoViewModel>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Crear()
        {
            var modelo = new CrearUsuarioViewModel();

            await CargarRolesAsync(modelo);

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(CrearUsuarioViewModel modelo)
        {
            var responsableId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(responsableId))
            {
                return Challenge();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var resultado = await servicioUsuarios.CrearAsync(
                        modelo.Nombre,
                        modelo.Usuario,
                        modelo.Contrasena,
                        modelo.Activo,
                        modelo.RolesSeleccionados,
                        responsableId);

                    if (resultado.Exitoso)
                    {
                        TempData["Exito"] = "Usuario creado correctamente.";

                        return RedirectToAction(nameof(Index));
                    }

                    foreach (var error in resultado.Errores)
                    {
                        ModelState.AddModelError(string.Empty, error);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error al crear un usuario.");

                    Response.StatusCode =
                        StatusCodes.Status500InternalServerError;

                    ModelState.AddModelError(
                        string.Empty,
                        "No fue posible completar la creación del usuario.");
                }
            }

            modelo.Contrasena = string.Empty;

            ModelState.SetModelValue(
                nameof(CrearUsuarioViewModel.Contrasena),
                string.Empty,
                string.Empty);

            await CargarRolesAsync(modelo);

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(
            CambiarEstadoUsuarioViewModel modelo)
        {
            var responsableId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(responsableId))
            {
                return Challenge();
            }

            if (!ModelState.IsValid || modelo.Activo is null)
            {
                TempData["Error"] =
                    "La solicitud no es válida. Actualice el listado e inténtelo nuevamente.";

                return RedirectToAction(nameof(Index));
            }

            try
            {
                var resultado = await servicioUsuarios.CambiarEstadoAsync(
                    modelo.Id,
                    modelo.Activo.Value,
                    responsableId);

                if (resultado.Exitoso)
                {
                    TempData["Exito"] = modelo.Activo.Value
                        ? "Usuario activado correctamente."
                        : "Usuario desactivado correctamente.";
                }
                else
                {
                    TempData["Error"] =
                        string.Join(" ", resultado.Errores);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error al cambiar el estado del usuario {UsuarioId}.",
                    modelo.Id);

                TempData["Error"] =
                    "No fue posible cambiar el estado. Actualice el listado e inténtelo nuevamente.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task CargarRolesAsync(CrearUsuarioViewModel modelo)
        {
            var roles = await servicioUsuarios.ObtenerRolesAsync();

            modelo.RolesDisponibles = roles
                .Select(r => new SelectListItem
                {
                    Value = r.Id,
                    Text = r.Name
                })
                .ToList();
        }
    }
}