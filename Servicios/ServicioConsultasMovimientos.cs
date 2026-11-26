using System.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Consultas;

namespace SistemaInventario.Servicios;

// Consultas de solo lectura. No excluyen originales anulados: su reversión es otro movimiento.
public sealed class ServicioConsultasMovimientos(ApplicationDbContext db)
{
    public Task<List<SelectListItem>> ProductosAsync() => db.Productos.AsNoTracking()
        .OrderBy(p => p.Codigo).Select(p => new SelectListItem(p.Codigo + " - " + p.Nombre + (p.Activo ? "" : " (inactivo)"), p.ProductoId.ToString())).ToListAsync();
    public Task<List<SelectListItem>> ProveedoresAsync() => db.Proveedores.AsNoTracking()
        .OrderBy(p => p.Nombre).Select(p => new SelectListItem(p.Nombre + (p.Activo ? "" : " (inactivo)"), p.ProveedorId.ToString())).ToListAsync();

    private static IQueryable<Movimiento> Fechas(IQueryable<Movimiento> q, FiltroFechas f)
    {
        // Las fechas de pantalla corresponden a Costa Rica (UTC-6), incluidos ambos días completos.
        if (f.Desde.HasValue)
        {
            var inicio = f.Desde.Value.ToDateTime(TimeOnly.MinValue).AddHours(6);
            q = q.Where(m => m.FechaRegistro >= inicio);
        }
        if (f.Hasta.HasValue)
        {
            var fin = f.Hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(6);
            q = q.Where(m => m.FechaRegistro < fin);
        }
        return q;
    }
    private IQueryable<DetalleMovimiento> Detalles(FiltroFechas f)
    {
        var movimientos = Fechas(db.Movimientos.AsNoTracking(), f).Select(m => m.MovimientoId);
        return db.DetallesMovimiento.AsNoTracking().Where(d => movimientos.Contains(d.MovimientoId));
    }
    private static async Task<List<FilaMovimientoConsulta>> PaginaAsync(IQueryable<DetalleMovimiento> q, FiltroFechas f)
    {
        f.Total = await q.CountAsync();
        f.Pagina = Math.Min(f.Pagina, f.Paginas);
        return await q.OrderByDescending(d => d.Movimiento.FechaRegistro).ThenByDescending(d => d.MovimientoId)
            .ThenBy(d => d.ProductoId).Skip((f.Pagina - 1) * 25).Take(25)
            .Select(d => new FilaMovimientoConsulta(d.MovimientoId, d.ProductoId, d.Producto.Codigo, d.Producto.Nombre,
                d.Movimiento.FechaRegistro, d.Movimiento.TipoMovimiento, d.Cantidad, d.EfectoInventario,
                d.Movimiento.ReferenciaDocumento, d.Movimiento.Motivo, d.Movimiento.Estado,
                d.Movimiento.Usuario.UserName ?? "", d.Movimiento.MovimientoAnuladoId, d.Movimiento.CompraOrigenId)).ToListAsync();
    }
    private async Task VerificarProductoAsync(int? id)
    {
        if (id.HasValue && !await db.Productos.AnyAsync(p => p.ProductoId == id))
            throw new ReglaNegocioException("El producto seleccionado no existe.");
    }

    public async Task HistorialAsync(HistorialViewModel f)
    {
        OperacionInventario.Validar(f);
        await VerificarProductoAsync(f.ProductoId);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        f.Filas = await PaginaAsync(Detalles(f).Where(d => d.ProductoId == f.ProductoId), f);
        await tx.CommitAsync();
        f.Consultado = true;
    }

    public async Task ReporteAsync(ReporteMovimientosViewModel f)
    {
        OperacionInventario.Validar(f);
        await VerificarProductoAsync(f.ProductoId);
        // Un mismo conjunto para el detalle y los totales, incluso durante escrituras concurrentes.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var q = Detalles(f);
        if (f.ProductoId.HasValue) q = q.Where(d => d.ProductoId == f.ProductoId);
        if (f.Tipo.HasValue) q = q.Where(d => d.Movimiento.TipoMovimiento == f.Tipo);
        var totales = await q.GroupBy(d => new { d.ProductoId, d.Producto.Codigo, d.Producto.Nombre })
            .OrderBy(g => g.Key.Codigo)
            .Select(g => new TotalProductoConsulta(g.Key.ProductoId, g.Key.Codigo, g.Key.Nombre,
                g.Sum(d => d.EfectoInventario > 0 ? (long)d.Cantidad : 0L),
                g.Sum(d => d.EfectoInventario < 0 ? (long)d.Cantidad : 0L)))
            .ToListAsync();
        var filas = await PaginaAsync(q, f);
        await tx.CommitAsync();
        f.Filas = filas;
        f.Totales = totales;
        f.Consultado = true;
    }

    private IQueryable<FilaCompraConsulta> FilasCompras(IQueryable<Movimiento> q) => q.Select(m => new FilaCompraConsulta(
        m.MovimientoId, m.FechaRegistro, m.Proveedor != null ? m.Proveedor.Nombre : "Sin proveedor", m.ReferenciaDocumento,
        m.Estado, m.Usuario.UserName ?? "", m.Detalles.Sum(d => (long)d.Cantidad),
        db.DetallesMovimiento.Where(d => d.Movimiento.CompraOrigenId == m.MovimientoId
            && d.Movimiento.TipoMovimiento == TipoMovimiento.DevolucionProveedor && d.Movimiento.Estado == EstadoMovimiento.Vigente)
            .Sum(d => (long?)d.Cantidad) ?? 0L));

    public async Task ComprasAsync(ConsultaComprasViewModel f)
    {
        OperacionInventario.Validar(f);
        if (f.ProveedorId.HasValue && !await db.Proveedores.AnyAsync(p => p.ProveedorId == f.ProveedorId))
            throw new ReglaNegocioException("El proveedor seleccionado no existe.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var q = Fechas(db.Movimientos.AsNoTracking().Where(m => m.TipoMovimiento == TipoMovimiento.Compra), f);
        if (f.ProveedorId.HasValue) q = q.Where(m => m.ProveedorId == f.ProveedorId);
        var referencia = f.Referencia?.Trim();
        if (!string.IsNullOrEmpty(referencia)) q = q.Where(m => m.ReferenciaDocumento != null && m.ReferenciaDocumento.Contains(referencia));
        f.Total = await q.CountAsync();
        f.Pagina = Math.Min(f.Pagina, f.Paginas);
        f.Filas = await FilasCompras(q.OrderByDescending(m => m.FechaRegistro).ThenByDescending(m => m.MovimientoId)
            .Skip((f.Pagina - 1) * 25).Take(25)).ToListAsync();
        await tx.CommitAsync();
        f.Consultado = true;
    }

    public async Task<DetalleCompraConsulta?> CompraAsync(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var compra = await FilasCompras(db.Movimientos.AsNoTracking()
            .Where(m => m.MovimientoId == id && m.TipoMovimiento == TipoMovimiento.Compra)).SingleOrDefaultAsync();
        if (compra is null) return null;
        var lineas = await db.DetallesMovimiento.AsNoTracking().Where(d => d.MovimientoId == id)
            .OrderBy(d => d.Producto.Codigo)
            .Select(d => new LineaCompraConsulta(d.ProductoId, d.Producto.Codigo, d.Producto.Nombre, d.Cantidad,
                db.DetallesMovimiento.Where(v => v.ProductoId == d.ProductoId && v.Movimiento.CompraOrigenId == id
                    && v.Movimiento.TipoMovimiento == TipoMovimiento.DevolucionProveedor && v.Movimiento.Estado == EstadoMovimiento.Vigente)
                    .Sum(v => (long?)v.Cantidad) ?? 0L)).ToListAsync();
        await tx.CommitAsync();
        return new DetalleCompraConsulta(compra, lineas);
    }
}
