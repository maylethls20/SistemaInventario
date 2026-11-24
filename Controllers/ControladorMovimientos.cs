using SistemaInventario.Servicios.Infraestructura;

namespace SistemaInventario.Controllers;

public abstract class ControladorMovimientos : ControladorInventario
{
    // Devuelve el número del movimiento registrado, 0 si era un reenvío ya registrado,
    // o null si la operación fue rechazada (los errores quedan en ModelState).
    protected async Task<int?> IntentarRegistrarAsync(Func<Task<int>> accion, ILogger logger)
    {
        try
        {
            return await accion();
        }
        catch (OperacionDuplicadaException ex)
        {
            TempData["Exito"] = ex.Message;
            return 0;
        }
        catch (ReglaNegocioException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo registrar el movimiento de inventario.");
            ModelState.AddModelError(string.Empty,
                "No fue posible guardar la operación y no se aplicó ningún cambio. Vuelva a intentarlo.");
        }
        return null;
    }
}
