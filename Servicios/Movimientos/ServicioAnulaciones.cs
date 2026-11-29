using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Servicios.Movimientos;

// RF-019: anulaciones. Exclusivo del Administrador (lo exige ManejadorPermiso).
// Crea un movimiento Anulacion con las mismas cantidades y el efecto contrario, y marca el
// original como Anulado. Ambos se conservan: el saldo reconstruido suma los dos efectos.
public sealed class ServicioAnulaciones(ApplicationDbContext db, NucleoMovimientos nucleo)
{
    public async Task ConsultarAsync(FiltroAnulacionesViewModel f)
    {
        var q = db.Movimientos.AsNoTracking()
            .Where(m => m.Estado == EstadoMovimiento.Vigente && m.TipoMovimiento != TipoMovimiento.Anulacion);
        if (f.Numero.HasValue) q = q.Where(m => m.MovimientoId == f.Numero.Value);
        if (f.Tipo.HasValue) q = q.Where(m => m.TipoMovimiento == f.Tipo.Value);
        f.Total = await q.CountAsync();
        f.Pagina = Math.Min(f.Pagina, f.Paginas);
        f.Filas = await q
            .OrderByDescending(m => m.FechaRegistro).ThenByDescending(m => m.MovimientoId)
            .Skip((f.Pagina - 1) * 25).Take(25)
            .Select(m => new FilaMovimientoViewModel(
                m.MovimientoId,
                m.FechaRegistro,
                m.TipoMovimiento,
                m.Usuario.UserName ?? "",
                m.Proveedor != null ? m.Proveedor.Nombre : null,
                m.ReferenciaDocumento,
                m.Motivo,
                m.Detalles.Count,
                m.Detalles.Sum(d => d.Cantidad)))
            .ToListAsync();
    }

    public async Task<AnulacionViewModel?> ObtenerAsync(int movimientoId)
    {
        var m = await db.Movimientos.AsNoTracking()
            .Include(x => x.Usuario)
            .Include(x => x.Proveedor)
            .Include(x => x.Detalles).ThenInclude(d => d.Producto)
            .SingleOrDefaultAsync(x => x.MovimientoId == movimientoId);
        if (m is null) return null;

        var modelo = new AnulacionViewModel
        {
            MovimientoId = m.MovimientoId,
            Tipo = m.TipoMovimiento,
            Estado = m.Estado,
            FechaUtc = m.FechaRegistro,
            Responsable = m.Usuario.UserName ?? "",
            Proveedor = m.Proveedor?.Nombre,
            Referencia = m.ReferenciaDocumento,
            MotivoOriginal = m.Motivo,
            CompraOrigenId = m.CompraOrigenId,
            Detalles = m.Detalles.OrderBy(d => d.Producto.Codigo).Select(d => new DetalleConsultaViewModel(
                NucleoMovimientos.Texto(d.Producto),
                d.Producto.Activo,
                d.Cantidad,
                d.EfectoInventario,
                d.Producto.ExistenciaActual,
                d.Producto.ExistenciaActual - d.Cantidad * d.EfectoInventario)).ToList()
        };
        modelo.Impedimentos = await ImpedimentosAsync(m);
        return modelo;
    }

    public async Task<int> AnularAsync(AnulacionViewModel m, ClaimsPrincipal actor)
    {
        if (m.MovimientoId <= 0) throw new ReglaNegocioException("Seleccione el movimiento que desea anular.");
        var motivo = NucleoMovimientos.Obligatorio(m.Motivo, "Motivo de la anulación", 300);

        return await nucleo.RegistrarAsync(
            actor,
            PermisosSistema.AnularMovimientos,
            m.ClaveOperacion,
            "AnulacionMovimiento",
            async () =>
            {
                // Orden de bloqueo: compra de origen (si es devolución) y luego el movimiento.
                var compraOrigenId = await db.Movimientos.AsNoTracking()
                    .Where(x => x.MovimientoId == m.MovimientoId && x.TipoMovimiento == TipoMovimiento.DevolucionProveedor)
                    .Select(x => x.CompraOrigenId)
                    .SingleOrDefaultAsync();
                if (compraOrigenId is int compraId) await nucleo.BloquearMovimientoAsync(compraId);

                var original = await nucleo.BloquearMovimientoAsync(m.MovimientoId)
                    ?? throw new ReglaNegocioException("El movimiento seleccionado no existe.");
                var impedimentos = await ImpedimentosAsync(original, validarExistencias: false);
                if (impedimentos.Count > 0)
                    throw new ReglaNegocioException("No se anuló el movimiento. " + string.Join(" ", impedimentos));

                var productos = await nucleo.BloquearProductosAsync(original.Detalles.Select(d => d.ProductoId));
                var errores = original.Detalles
                    .Where(d => (long)productos[d.ProductoId].ExistenciaActual - (long)d.Cantidad * d.EfectoInventario < 0)
                    .Select(d => $"El producto {NucleoMovimientos.Texto(productos[d.ProductoId])} quedaría con existencias negativas " +
                        $"(existencia actual {productos[d.ProductoId].ExistenciaActual}, se descontarían {d.Cantidad}).")
                    .ToList();
                if (errores.Count > 0)
                    throw new ReglaNegocioException("No se anuló el movimiento. " + string.Join(" ", errores));

                // Se permiten productos inactivos.
                var anulacion = new Movimiento
                {
                    TipoMovimiento = TipoMovimiento.Anulacion,
                    MovimientoAnuladoId = original.MovimientoId,
                    Motivo = motivo
                };
                foreach (var detalle in original.Detalles)
                    anulacion.Detalles.Add(NucleoMovimientos.Aplicar(
                        productos[detalle.ProductoId], detalle.Cantidad, -detalle.EfectoInventario));
                original.Estado = EstadoMovimiento.Anulado;
                return anulacion;
            },
            mov => $"Anulación del movimiento N.º {m.MovimientoId}. Motivo: {motivo}");
    }

    private async Task<List<string>> ImpedimentosAsync(Movimiento m, bool validarExistencias = true)
    {
        var impedimentos = new List<string>();
        if (m.TipoMovimiento == TipoMovimiento.Anulacion)
        {
            impedimentos.Add("No se puede anular una anulación.");
            return impedimentos;
        }
        if (m.Estado == EstadoMovimiento.Anulado)
        {
            impedimentos.Add("El movimiento ya está anulado.");
            return impedimentos;
        }
        if (m.TipoMovimiento == TipoMovimiento.Compra)
        {
            var devoluciones = await db.Movimientos.AsNoTracking()
                .Where(x => x.CompraOrigenId == m.MovimientoId
                    && x.TipoMovimiento == TipoMovimiento.DevolucionProveedor
                    && x.Estado == EstadoMovimiento.Vigente)
                .OrderBy(x => x.MovimientoId)
                .Select(x => x.MovimientoId)
                .ToListAsync();
            if (devoluciones.Count > 0)
                impedimentos.Add("La compra tiene devoluciones vigentes (N.º " + string.Join(", ", devoluciones) +
                    "). Anule primero esas devoluciones.");
        }
        if (validarExistencias)
        {
            foreach (var d in m.Detalles.Where(d => d.Producto is not null))
                if (d.Producto.ExistenciaActual - d.Cantidad * d.EfectoInventario < 0)
                    impedimentos.Add($"El producto {NucleoMovimientos.Texto(d.Producto)} quedaría con existencias negativas " +
                        $"(existencia actual {d.Producto.ExistenciaActual}, se descontarían {d.Cantidad}).");
        }
        return impedimentos;
    }
}
