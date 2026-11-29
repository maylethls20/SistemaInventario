using System.Security.Claims;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Servicios.Movimientos;

// RF-018: ajustes de inventario. Exclusivo del Administrador (lo exige ManejadorPermiso).
// El ajuste es un movimiento nuevo; los movimientos anteriores no se modifican.
public sealed class ServicioAjustes(ApplicationDbContext db, NucleoMovimientos nucleo)
{
    public async Task CargarOpcionesAsync(AjusteViewModel m) =>
        m.Productos = await OpcionesProductos.TodosAsync(db);

    public async Task<int> RegistrarAsync(AjusteViewModel m, ClaimsPrincipal actor)
    {
        if (m.ProductoId is not > 0) throw new ReglaNegocioException("Seleccione un producto.");
        if (m.Tipo is not (TipoAjuste.Aumento or TipoAjuste.Disminucion))
            throw new ReglaNegocioException("Seleccione si el ajuste es un aumento o una disminución.");
        if (m.Cantidad is not > 0) throw new ReglaNegocioException("La cantidad debe ser un número entero mayor que cero.");
        if (m.Cantidad > NucleoMovimientos.CantidadMaxima)
            throw new ReglaNegocioException($"La cantidad máxima es {NucleoMovimientos.CantidadMaxima}.");
        var justificacion = NucleoMovimientos.Obligatorio(m.Justificacion, "Justificación", 300);
        var productoId = m.ProductoId.Value;
        var cantidad = m.Cantidad.Value;
        var efecto = m.Tipo == TipoAjuste.Aumento ? 1 : -1;

        return await nucleo.RegistrarAsync(
            actor,
            PermisosSistema.RegistrarAjustes,
            m.ClaveOperacion,
            "RegistroAjuste",
            async () =>
            {
                // Se permiten productos inactivos.
                var producto = (await nucleo.BloquearProductosAsync([productoId]))[productoId];
                if (efecto < 0 && producto.ExistenciaActual < cantidad)
                    throw new ReglaNegocioException(
                        $"No se registró el ajuste: el producto {NucleoMovimientos.Texto(producto)} tiene {producto.ExistenciaActual} " +
                        $"unidad(es) y una disminución de {cantidad} dejaría existencias negativas.");

                var movimiento = new Movimiento { TipoMovimiento = TipoMovimiento.Ajuste, Motivo = justificacion };
                movimiento.Detalles.Add(NucleoMovimientos.Aplicar(producto, cantidad, efecto));
                return movimiento;
            },
            mov => $"Ajuste de {(efecto > 0 ? "aumento" : "disminución")} de {cantidad} unidad(es). Justificación: {justificacion}");
    }
}
