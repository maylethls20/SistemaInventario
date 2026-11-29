using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;

namespace SistemaInventario.Controllers
{
    [Authorize(Policy = PermisosSistema.ConsultarExistencias)]
    public class ExistenciasController(
        ServicioExistencias servicioExistencias,
        ILogger<ExistenciasController> logger) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                var existencias =
                    await servicioExistencias.ConsultarAsync();

                return View(existencias);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error al consultar las existencias.");

                Response.StatusCode =
                    StatusCodes.Status500InternalServerError;

                ViewData["ErrorConsulta"] =
                    "No fue posible cargar las existencias. Inténtelo nuevamente.";

                return View(
                    new List<SistemaInventario.ViewModels.ExistenciaViewModel>());
            }
        }
    }
}