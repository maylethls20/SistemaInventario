namespace SistemaInventario.Servicios.Infraestructura;

// Se lanza cuando un formulario ya enviado vuelve a llegar al servidor (doble clic o reenvío).
// No es un error: la operación original ya quedó registrada y no se aplica de nuevo.
public sealed class OperacionDuplicadaException()
    : Exception("Esta operación ya había sido registrada. No se aplicó nuevamente.");
