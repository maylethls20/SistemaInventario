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
        ServicioEdicionUsuarios servicioEdicionUsuarios,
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
            var modelo = new CrearUsuarioViewModel
            {
                RolesDisponibles = await ObtenerOpcionesRolesAsync()
            };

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
                        responsableId,
                        modelo.Correo);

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

            modelo.RolesDisponibles = await ObtenerOpcionesRolesAsync();

            return View(modelo);
        }

        [HttpGet]
        public async Task<IActionResult> Editar(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            try
            {
                var modelo = await servicioEdicionUsuarios.ObtenerAsync(id);

                if (modelo is null)
                {
                    return NotFound();
                }

                modelo.RolesDisponibles =
                    await ObtenerOpcionesRolesAsync();

                return View(modelo);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error al cargar la edición del usuario {UsuarioId}.",
                    id);

                TempData["Error"] =
                    "No fue posible cargar el usuario para editarlo.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(EditarUsuarioViewModel modelo)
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
                    var resultado =
                        await servicioEdicionUsuarios.ActualizarAsync(
                            modelo,
                            responsableId);

                    if (resultado.Exitoso)
                    {
                        TempData["Exito"] =
                            "Usuario actualizado correctamente.";

                        return RedirectToAction(nameof(Index));
                    }

                    foreach (var error in resultado.Errores)
                    {
                        ModelState.AddModelError(string.Empty, error);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Error al editar el usuario {UsuarioId}.",
                        modelo.Id);

                    Response.StatusCode =
                        StatusCodes.Status500InternalServerError;

                    ModelState.AddModelError(
                        string.Empty,
                        "No fue posible actualizar el usuario.");
                }
            }

            modelo.RolesDisponibles = await ObtenerOpcionesRolesAsync();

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

        private async Task<List<SelectListItem>> ObtenerOpcionesRolesAsync()
        {
            var roles = await servicioUsuarios.ObtenerRolesAsync();

            return roles
                .Select(r => new SelectListItem
                {
                    Value = r.Id,
                    Text = r.Name
                })
                .ToList();
        }
    }
}