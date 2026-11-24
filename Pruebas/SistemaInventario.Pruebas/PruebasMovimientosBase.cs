using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Pruebas;

public abstract class PruebasMovimientosBase(BaseDatosPruebas bd)
{
    protected BaseDatosPruebas Bd { get; } = bd;
    private static int consecutivo;

    // Ejecuta una acción con un alcance (y DbContext) nuevo, como una solicitud HTTP independiente.
    protected async Task<T> ConServicioAsync<TServicio, T>(Func<TServicio, Task<T>> accion) where TServicio : notnull
    {
        await using var scope = Bd.Servicios.CreateAsyncScope();
        return await accion(scope.ServiceProvider.GetRequiredService<TServicio>());
    }

    protected async Task<T> ConDbAsync<T>(Func<ApplicationDbContext, Task<T>> accion)
    {
        await using var scope = Bd.Servicios.CreateAsyncScope();
        return await accion(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    protected Task<int> CrearProductoAsync(bool activo = true) => ConDbAsync(async db =>
    {
        var n = Interlocked.Increment(ref consecutivo);
        var producto = new Producto
        {
            Codigo = $"PR-{Guid.NewGuid():N}"[..20],
            Nombre = $"Producto de prueba {n}",
            CategoriaId = Bd.CategoriaId,
            MarcaId = Bd.MarcaId,
            CostoReferencia = 10,
            PrecioVenta = 15,
            Activo = activo
        };
        db.Productos.Add(producto);
        await db.SaveChangesAsync();
        return producto.ProductoId;
    });

    protected Task<int> CrearProveedorAsync(bool activo = true) => ConDbAsync(async db =>
    {
        var proveedor = new Proveedor
        {
            Identificacion = Guid.NewGuid().ToString("N")[..20],
            Nombre = "Proveedor de prueba",
            Activo = activo
        };
        db.Proveedores.Add(proveedor);
        await db.SaveChangesAsync();
        return proveedor.ProveedorId;
    });

    protected Task CambiarEstadoProductoAsync(int productoId, bool activo) => ConDbAsync(async db =>
        await db.Productos.Where(p => p.ProductoId == productoId).ExecuteUpdateAsync(s => s.SetProperty(p => p.Activo, activo)));

    protected Task CambiarEstadoProveedorAsync(int proveedorId, bool activo) => ConDbAsync(async db =>
        await db.Proveedores.Where(p => p.ProveedorId == proveedorId).ExecuteUpdateAsync(s => s.SetProperty(p => p.Activo, activo)));

    protected Task<int> ExistenciaAsync(int productoId) => ConDbAsync(db =>
        db.Productos.AsNoTracking().Where(p => p.ProductoId == productoId).Select(p => p.ExistenciaActual).SingleAsync());

    // Saldo reconstruido desde los detalles: suma Cantidad × EfectoInventario de TODOS los movimientos,
    // incluidos los anulados y sus anulaciones.
    protected Task<int> SaldoReconstruidoAsync(int productoId) => ConDbAsync(db =>
        db.DetallesMovimiento.Where(d => d.ProductoId == productoId).SumAsync(d => d.Cantidad * d.EfectoInventario));

    protected async Task AfirmarExistenciaAsync(int productoId, int esperada)
    {
        Assert.Equal(esperada, await ExistenciaAsync(productoId));
        Assert.Equal(esperada, await SaldoReconstruidoAsync(productoId));
    }

    protected static List<LineaMovimientoViewModel> Lineas(params (int ProductoId, int Cantidad)[] lineas) =>
        lineas.Select(l => new LineaMovimientoViewModel { ProductoId = l.ProductoId, Cantidad = l.Cantidad }).ToList();

    protected Task<int> CompraAsync(int proveedorId, params (int, int)[] lineas) =>
        CompraComoAsync(Bd.Encargado, proveedorId, lineas);

    protected Task<int> CompraComoAsync(ClaimsPrincipal actor, int proveedorId, params (int, int)[] lineas) =>
        ConServicioAsync<ServicioEntradas, int>(s => s.RegistrarAsync(new EntradaViewModel
        {
            ClaveOperacion = Guid.NewGuid(),
            Tipo = TipoMovimiento.Compra,
            ProveedorId = proveedorId,
            Referencia = "FAC-001",
            Lineas = Lineas(lineas)
        }, actor));

    protected Task<int> InventarioInicialAsync(params (int, int)[] lineas) =>
        ConServicioAsync<ServicioEntradas, int>(s => s.RegistrarAsync(new EntradaViewModel
        {
            ClaveOperacion = Guid.NewGuid(),
            Tipo = TipoMovimiento.InventarioInicial,
            Referencia = "Conteo inicial",
            Lineas = Lineas(lineas)
        }, Bd.Encargado));

    protected Task<int> SalidaAsync(params (int, int)[] lineas) => SalidaConClaveAsync(Guid.NewGuid(), lineas);

    protected Task<int> SalidaConClaveAsync(Guid clave, params (int, int)[] lineas) =>
        ConServicioAsync<ServicioSalidas, int>(s => s.RegistrarAsync(new SalidaViewModel
        {
            ClaveOperacion = clave,
            Motivo = "Venta de mostrador",
            Lineas = Lineas(lineas)
        }, Bd.Encargado));

    protected Task<int> DevolucionAsync(int compraId, params (int ProductoId, int? Cantidad)[] lineas) =>
        ConServicioAsync<ServicioDevoluciones, int>(s => s.RegistrarAsync(new DevolucionViewModel
        {
            ClaveOperacion = Guid.NewGuid(),
            CompraId = compraId,
            Motivo = "Producto defectuoso",
            Lineas = lineas.Select(l => new LineaDevolucionViewModel { ProductoId = l.ProductoId, Cantidad = l.Cantidad }).ToList()
        }, Bd.Encargado));

    protected Task<int> AjusteAsync(ClaimsPrincipal actor, int productoId, TipoAjuste tipo, int cantidad) =>
        ConServicioAsync<ServicioAjustes, int>(s => s.RegistrarAsync(new AjusteViewModel
        {
            ClaveOperacion = Guid.NewGuid(),
            ProductoId = productoId,
            Tipo = tipo,
            Cantidad = cantidad,
            Justificacion = "Conteo físico"
        }, actor));

    protected Task<int> AnularAsync(int movimientoId, ClaimsPrincipal? actor = null, Guid? clave = null) =>
        ConServicioAsync<ServicioAnulaciones, int>(s => s.AnularAsync(new AnulacionViewModel
        {
            ClaveOperacion = clave ?? Guid.NewGuid(),
            MovimientoId = movimientoId,
            Motivo = "Registro equivocado"
        }, actor ?? Bd.Administrador));

    protected Task<Movimiento> MovimientoAsync(int id) => ConDbAsync(db =>
        db.Movimientos.AsNoTracking().Include(m => m.Detalles).SingleAsync(m => m.MovimientoId == id));

    protected Task<int> ContarMovimientosAsync(int productoId) => ConDbAsync(db =>
        db.DetallesMovimiento.CountAsync(d => d.ProductoId == productoId));
}
