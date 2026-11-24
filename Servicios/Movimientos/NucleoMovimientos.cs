using System.Data;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Servicios.Movimientos;

// Reglas comunes a todos los movimientos de inventario.
//
// Integridad y concurrencia:
// - Cada operación corre en una sola transacción (OperacionInventario): movimiento, detalles,
//   existencias y auditoría se confirman juntos o no se guarda nada.
// - La clave del formulario se reserva con sp_getapplock: un reenvío espera a que termine el
//   primero y luego detecta que ya existe (además hay un índice único como respaldo).
// - Los productos se bloquean con UPDLOCK/HOLDLOCK en orden ascendente antes de validar
//   existencias, de modo que dos usuarios no puedan consumir las mismas unidades.
// - Las compras y los movimientos a anular también se bloquean antes de validar devoluciones
//   y anulaciones. Orden de bloqueo: compra -> movimiento -> productos (evita interbloqueos).
public sealed class NucleoMovimientos(ApplicationDbContext db, OperacionInventario operacion)
{
    public const int MaximoLineas = 100;
    public const int CantidadMaxima = 1_000_000;

    public async Task<int> RegistrarAsync(
        ClaimsPrincipal actor,
        string permiso,
        Guid claveOperacion,
        string accionAuditoria,
        Func<Task<Movimiento>> construir,
        Func<Movimiento, string> descripcionAuditoria)
    {
        if (claveOperacion == Guid.Empty)
            throw new ReglaNegocioException("El formulario no es válido o venció. Ábralo nuevamente.");
        var usuarioId = actor.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new ReglaNegocioException("No se pudo identificar al usuario responsable.");

        Movimiento? registrado = null;
        var confirmado = false;
        try
        {
            await operacion.EjecutarAsync(actor, permiso, async () =>
            {
                await ReservarClaveAsync(claveOperacion);
                if (await db.Movimientos.AnyAsync(m => m.ClaveOperacion == claveOperacion))
                    throw new OperacionDuplicadaException();

                var movimiento = await construir();
                movimiento.UsuarioId = usuarioId;
                movimiento.FechaRegistro = DateTime.UtcNow;
                movimiento.Estado = EstadoMovimiento.Vigente;
                movimiento.ClaveOperacion = claveOperacion;
                db.Movimientos.Add(movimiento);
                await db.SaveChangesAsync();

                operacion.Auditar(actor, accionAuditoria, "Movimiento", movimiento.MovimientoId,
                    Recortar(descripcionAuditoria(movimiento), 1000));
                registrado = movimiento;
            }, IsolationLevel.ReadCommitted);
            confirmado = true;
        }
        catch (Exception ex) when (Traducir(ex) is { } traducida)
        {
            throw traducida;
        }
        finally
        {
            // Si falló, no dejar entidades pendientes en el contexto de la solicitud.
            if (!confirmado) db.ChangeTracker.Clear();
        }

        return registrado!.MovimientoId;
    }

    public async Task<Dictionary<int, Producto>> BloquearProductosAsync(IEnumerable<int> ids)
    {
        var productos = new Dictionary<int, Producto>();
        foreach (var id in ids.Distinct().Order())
        {
            var producto = await db.Productos
                .FromSql($"SELECT * FROM [Productos] WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE [ProductoId] = {id}")
                .SingleOrDefaultAsync()
                ?? throw new ReglaNegocioException($"El producto seleccionado (identificador {id}) no existe.");
            productos[id] = producto;
        }
        return productos;
    }

    public Task<Movimiento?> BloquearMovimientoAsync(int movimientoId) =>
        db.Movimientos
            .FromSql($"SELECT * FROM [Movimientos] WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE [MovimientoId] = {movimientoId}")
            .Include(m => m.Detalles)
            .SingleOrDefaultAsync();

    // Cantidad devuelta por producto en devoluciones vigentes de una compra.
    public Task<Dictionary<int, int>> DevueltoPorProductoAsync(int compraId) =>
        db.DetallesMovimiento
            .Where(d => d.Movimiento.CompraOrigenId == compraId
                && d.Movimiento.TipoMovimiento == TipoMovimiento.DevolucionProveedor
                && d.Movimiento.Estado == EstadoMovimiento.Vigente)
            .GroupBy(d => d.ProductoId)
            .Select(g => new { ProductoId = g.Key, Total = g.Sum(d => d.Cantidad) })
            .ToDictionaryAsync(x => x.ProductoId, x => x.Total);

    // El inventario inicial solo se permite si el producto no tiene movimientos, salvo un
    // inventario inicial anulado y la anulación que lo revierte.
    public Task<bool> ImpideInventarioInicialAsync(int productoId) =>
        db.DetallesMovimiento.AnyAsync(d => d.ProductoId == productoId
            && !((d.Movimiento.TipoMovimiento == TipoMovimiento.InventarioInicial
                    && d.Movimiento.Estado == EstadoMovimiento.Anulado)
                || (d.Movimiento.TipoMovimiento == TipoMovimiento.Anulacion
                    && d.Movimiento.MovimientoAnulado != null
                    && d.Movimiento.MovimientoAnulado.TipoMovimiento == TipoMovimiento.InventarioInicial)));

    // Crea el detalle y actualiza la existencia. La variación es Cantidad × EfectoInventario.
    public static DetalleMovimiento Aplicar(Producto producto, int cantidad, int efecto)
    {
        if (cantidad <= 0) throw new ReglaNegocioException("La cantidad debe ser un número entero mayor que cero.");
        if (efecto is not (1 or -1)) throw new ArgumentOutOfRangeException(nameof(efecto));
        var nueva = (long)producto.ExistenciaActual + (long)cantidad * efecto;
        if (nueva < 0)
            throw new ReglaNegocioException(
                $"La operación dejaría al producto {Texto(producto)} con existencias negativas.");
        if (nueva > int.MaxValue)
            throw new ReglaNegocioException($"La existencia del producto {Texto(producto)} superaría el máximo permitido.");
        producto.ExistenciaActual = (int)nueva;
        return new DetalleMovimiento { ProductoId = producto.ProductoId, Cantidad = cantidad, EfectoInventario = efecto };
    }

    public static List<(int ProductoId, int Cantidad)> ValidarLineas(IEnumerable<LineaMovimientoViewModel>? lineas)
    {
        var lista = lineas?.ToList() ?? new List<LineaMovimientoViewModel>();
        if (lista.Count == 0) throw new ReglaNegocioException("Agregue al menos un producto.");
        if (lista.Count > MaximoLineas)
            throw new ReglaNegocioException($"Puede registrar hasta {MaximoLineas} productos por operación.");

        var errores = new List<string>();
        var vistos = new HashSet<int>();
        var resultado = new List<(int, int)>();
        for (var i = 0; i < lista.Count; i++)
        {
            var fila = i + 1;
            var linea = lista[i] ?? new LineaMovimientoViewModel();
            var productoValido = linea.ProductoId is > 0;
            if (!productoValido) errores.Add($"Fila {fila}: seleccione un producto.");
            if (linea.Cantidad is null) errores.Add($"Fila {fila}: ingrese la cantidad.");
            else if (linea.Cantidad <= 0) errores.Add($"Fila {fila}: la cantidad debe ser un número entero mayor que cero.");
            else if (linea.Cantidad > CantidadMaxima) errores.Add($"Fila {fila}: la cantidad máxima por producto es {CantidadMaxima}.");
            if (productoValido && !vistos.Add(linea.ProductoId!.Value))
                errores.Add($"Fila {fila}: el producto está repetido. Indique cada producto una sola vez.");
            if (errores.Count == 0) resultado.Add((linea.ProductoId!.Value, linea.Cantidad!.Value));
        }
        if (errores.Count > 0) throw new ReglaNegocioException(string.Join(" ", errores));
        return resultado;
    }

    public static string Obligatorio(string? valor, string campo, int maximo)
    {
        var texto = valor?.Trim();
        if (string.IsNullOrEmpty(texto)) throw new ReglaNegocioException($"El campo {campo} es obligatorio.");
        if (texto.Length > maximo) throw new ReglaNegocioException($"El campo {campo} admite hasta {maximo} caracteres.");
        return texto;
    }

    public static string Texto(Producto p) => $"{p.Codigo} - {p.Nombre}";

    private static string Recortar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..maximo];

    private async Task ReservarClaveAsync(Guid clave)
    {
        var recurso = $"Movimiento:{clave:N}";
        await db.Database.ExecuteSqlAsync($"""
            DECLARE @resultado int;
            EXEC @resultado = sp_getapplock @Resource = {recurso}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @resultado < 0 THROW 51000, 'No fue posible reservar la operación.', 1;
            """);
    }

    private static Exception? Traducir(Exception ex)
    {
        if (ex is ReglaNegocioException or OperacionDuplicadaException) return null;
        SqlException? sql = null;
        for (var actual = ex; actual is not null && sql is null; actual = actual.InnerException)
            sql = actual as SqlException;
        if (sql is null) return null;

        return sql.Number switch
        {
            2601 or 2627 when sql.Message.Contains("IX_Movimientos_ClaveOperacion") =>
                new OperacionDuplicadaException(),
            2601 or 2627 when sql.Message.Contains("IX_Movimientos_MovimientoAnuladoId") =>
                new ReglaNegocioException("El movimiento ya fue anulado por otra operación."),
            547 when sql.Message.Contains("CK_Productos_ExistenciaActual") =>
                new ReglaNegocioException("La operación dejaría existencias negativas. Revise las existencias y vuelva a intentarlo."),
            1205 =>
                new ReglaNegocioException("Otra operación modificó el inventario al mismo tiempo. No se aplicó ningún cambio; revise los datos y vuelva a intentarlo."),
            1222 or 51000 or -2 =>
                new ReglaNegocioException("El inventario está ocupado por otra operación. No se aplicó ningún cambio; vuelva a intentarlo en unos segundos."),
            _ => null
        };
    }
}
