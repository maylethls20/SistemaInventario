using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Servicios.Movimientos;

// RF-013: devoluciones a proveedores a partir de una compra vigente.
// No incluye reembolsos ni notas de crédito.
public sealed class ServicioDevoluciones(ApplicationDbContext db, NucleoMovimientos nucleo)
{
    public async Task ConsultarComprasAsync(FiltroComprasViewModel f)
    {
        var q = db.Movimientos.AsNoTracking()
            .Where(m => m.TipoMovimiento == TipoMovimiento.Compra && m.Estado == EstadoMovimiento.Vigente);
        var texto = f.Buscar?.Trim();
        if (!string.IsNullOrEmpty(texto))
        {
            if (int.TryParse(texto, out var numero))
                q = q.Where(m => m.MovimientoId == numero
                    || (m.ReferenciaDocumento != null && m.ReferenciaDocumento.Contains(texto)));
            else
                q = q.Where(m => (m.ReferenciaDocumento != null && m.ReferenciaDocumento.Contains(texto))
                    || (m.Proveedor != null && m.Proveedor.Nombre.Contains(texto)));
        }
        f.Total = await q.CountAsync();
        f.Pagina = Math.Min(f.Pagina, f.Paginas);
        f.Filas = await q
            .OrderByDescending(m => m.FechaRegistro).ThenByDescending(m => m.MovimientoId)
            .Skip((f.Pagina - 1) * 25).Take(25)
            .Select(m => new FilaCompraViewModel(
                m.MovimientoId,
                m.FechaRegistro,
                m.Proveedor != null ? m.Proveedor.Nombre : "",
                m.ReferenciaDocumento,
                m.Detalles.Sum(d => d.Cantidad),
                db.DetallesMovimiento
                    .Where(d => d.Movimiento.CompraOrigenId == m.MovimientoId
                        && d.Movimiento.TipoMovimiento == TipoMovimiento.DevolucionProveedor
                        && d.Movimiento.Estado == EstadoMovimiento.Vigente)
                    .Sum(d => d.Cantidad)))
            .ToListAsync();
    }

    // Devuelve null si la compra no existe o no está vigente.
    public async Task<DevolucionViewModel?> ObtenerFormularioAsync(int compraId)
    {
        var compra = await db.Movimientos.AsNoTracking()
            .Include(m => m.Proveedor)
            .Include(m => m.Detalles).ThenInclude(d => d.Producto)
            .SingleOrDefaultAsync(m => m.MovimientoId == compraId
                && m.TipoMovimiento == TipoMovimiento.Compra
                && m.Estado == EstadoMovimiento.Vigente);
        if (compra is null) return null;

        var devuelto = await nucleo.DevueltoPorProductoAsync(compraId);
        return new DevolucionViewModel
        {
            CompraId = compra.MovimientoId,
            FechaCompraUtc = compra.FechaRegistro,
            Proveedor = compra.Proveedor?.Nombre ?? "",
            ProveedorActivo = compra.Proveedor?.Activo ?? false,
            Referencia = compra.ReferenciaDocumento,
            Lineas = compra.Detalles.OrderBy(d => d.Producto.Codigo).Select(d =>
            {
                var yaDevuelto = devuelto.GetValueOrDefault(d.ProductoId);
                return new LineaDevolucionViewModel
                {
                    ProductoId = d.ProductoId,
                    Producto = NucleoMovimientos.Texto(d.Producto),
                    ProductoActivo = d.Producto.Activo,
                    Comprada = d.Cantidad,
                    Devuelta = yaDevuelto,
                    Pendiente = d.Cantidad - yaDevuelto,
                    Existencia = d.Producto.ExistenciaActual
                };
            }).ToList()
        };
    }

    public async Task<int> RegistrarAsync(DevolucionViewModel m, ClaimsPrincipal actor)
    {
        if (m.CompraId <= 0) throw new ReglaNegocioException("Seleccione la compra de la que proviene la devolución.");
        var motivo = NucleoMovimientos.Obligatorio(m.Motivo, "Motivo", 300);

        // Las filas sin cantidad corresponden a productos que no se devuelven.
        var conCantidad = (m.Lineas ?? new())
            .Where(l => l is not null && l.Cantidad is not null)
            .Select(l => new LineaMovimientoViewModel { ProductoId = l.ProductoId, Cantidad = l.Cantidad })
            .ToList();
        if (conCantidad.Count == 0)
            throw new ReglaNegocioException("Indique la cantidad a devolver de al menos un producto.");
        var lineas = NucleoMovimientos.ValidarLineas(conCantidad);

        return await nucleo.RegistrarAsync(
            actor,
            PermisosSistema.RegistrarDevoluciones,
            m.ClaveOperacion,
            "RegistroDevolucionProveedor",
            async () =>
            {
                // Bloquear la compra serializa las devoluciones y anulaciones que dependen de ella.
                var compra = await nucleo.BloquearMovimientoAsync(m.CompraId)
                    ?? throw new ReglaNegocioException("La compra seleccionada no existe.");
                if (compra.TipoMovimiento != TipoMovimiento.Compra)
                    throw new ReglaNegocioException("Las devoluciones solo pueden registrarse a partir de una compra.");
                if (compra.Estado != EstadoMovimiento.Vigente)
                    throw new ReglaNegocioException("La compra seleccionada está anulada; no admite devoluciones.");

                var devuelto = await nucleo.DevueltoPorProductoAsync(compra.MovimientoId);
                var productos = await nucleo.BloquearProductosAsync(lineas.Select(l => l.ProductoId));
                var errores = new List<string>();
                foreach (var (productoId, cantidad) in lineas)
                {
                    var producto = productos[productoId];
                    var detalleCompra = compra.Detalles.SingleOrDefault(d => d.ProductoId == productoId);
                    if (detalleCompra is null)
                    {
                        errores.Add($"El producto {NucleoMovimientos.Texto(producto)} no forma parte de la compra N.º {compra.MovimientoId}.");
                        continue;
                    }
                    var pendiente = detalleCompra.Cantidad - devuelto.GetValueOrDefault(productoId);
                    if (cantidad > pendiente)
                        errores.Add($"El producto {NucleoMovimientos.Texto(producto)} tiene {pendiente} unidad(es) pendiente(s) de devolver " +
                            $"de esta compra y se solicitaron {cantidad}.");
                    else if (cantidad > producto.ExistenciaActual)
                        errores.Add($"El producto {NucleoMovimientos.Texto(producto)} solo tiene {producto.ExistenciaActual} " +
                            $"unidad(es) disponible(s) y se solicitaron {cantidad}.");
                }
                if (errores.Count > 0)
                    throw new ReglaNegocioException("No se registró la devolución. " + string.Join(" ", errores));

                // Se permiten productos y proveedores inactivos: corresponden a compras anteriores.
                var movimiento = new Movimiento
                {
                    TipoMovimiento = TipoMovimiento.DevolucionProveedor,
                    ProveedorId = compra.ProveedorId,
                    CompraOrigenId = compra.MovimientoId,
                    Motivo = motivo
                };
                foreach (var (productoId, cantidad) in lineas)
                    movimiento.Detalles.Add(NucleoMovimientos.Aplicar(productos[productoId], cantidad, -1));
                return movimiento;
            },
            mov => $"Devolución de la compra N.º {m.CompraId} por motivo: {motivo}. " +
                $"{mov.Detalles.Count} producto(s), {mov.Detalles.Sum(d => d.Cantidad)} unidad(es).");
    }
}
