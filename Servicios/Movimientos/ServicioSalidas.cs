using System.Security.Claims;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Servicios.Movimientos;

// RF-011: salidas de productos. No incluye facturación ni cobros.
public sealed class ServicioSalidas(ApplicationDbContext db, NucleoMovimientos nucleo)
{
    public async Task CargarOpcionesAsync(SalidaViewModel m) =>
        m.Productos = await OpcionesProductos.ActivosAsync(db);

    public async Task<int> RegistrarAsync(SalidaViewModel m, ClaimsPrincipal actor)
    {
        var motivo = NucleoMovimientos.Obligatorio(m.Motivo, "Motivo", 200);
        var lineas = NucleoMovimientos.ValidarLineas(m.Lineas);

        return await nucleo.RegistrarAsync(
            actor,
            PermisosSistema.RegistrarSalidas,
            m.ClaveOperacion,
            "RegistroSalida",
            async () =>
            {
                // La disponibilidad se verifica con los productos bloqueados, al confirmar.
                var productos = await nucleo.BloquearProductosAsync(lineas.Select(l => l.ProductoId));
                var errores = new List<string>();
                foreach (var (productoId, cantidad) in lineas)
                {
                    var producto = productos[productoId];
                    if (!producto.Activo)
                        errores.Add($"El producto {NucleoMovimientos.Texto(producto)} está inactivo.");
                    else if (producto.ExistenciaActual < cantidad)
                        errores.Add($"El producto {NucleoMovimientos.Texto(producto)} solo tiene {producto.ExistenciaActual} " +
                            $"unidad(es) disponible(s) y se solicitaron {cantidad}.");
                }
                if (errores.Count > 0)
                    throw new ReglaNegocioException("No se registró la salida. " + string.Join(" ", errores));

                var movimiento = new Movimiento { TipoMovimiento = TipoMovimiento.Salida, Motivo = motivo };
                foreach (var (productoId, cantidad) in lineas)
                    movimiento.Detalles.Add(NucleoMovimientos.Aplicar(productos[productoId], cantidad, -1));
                return movimiento;
            },
            mov => $"Salida por motivo: {motivo}. {mov.Detalles.Count} producto(s), {mov.Detalles.Sum(d => d.Cantidad)} unidad(es).");
    }
}
