using Microsoft.EntityFrameworkCore;
using SistemaInventario.Models.Enums;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public class PruebasDevolucionesAjustesAnulaciones(BaseDatosPruebas bd) : PruebasMovimientosBase(bd)
{
    // ---------- Devoluciones a proveedores (RF-013) ----------

    [Fact]
    public async Task Devoluciones_ParcialesYAcumuladas_HastaElLimite()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));

        var primera = await DevolucionAsync(compra, (producto, 4));
        await AfirmarExistenciaAsync(producto, 6);
        await DevolucionAsync(compra, (producto, 6));
        await AfirmarExistenciaAsync(producto, 0);

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (producto, 1)));
        Assert.Contains("0 unidad(es) pendiente(s)", error.Message);

        var devolucion = await MovimientoAsync(primera);
        Assert.Equal(TipoMovimiento.DevolucionProveedor, devolucion.TipoMovimiento);
        Assert.Equal(compra, devolucion.CompraOrigenId);
        Assert.Equal(proveedor, devolucion.ProveedorId);
        Assert.All(devolucion.Detalles, d => Assert.Equal(-1, d.EfectoInventario));
    }

    [Fact]
    public async Task Devolucion_SuperiorALaCantidadPendiente_SeRechaza()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((producto, 20));
        var compra = await CompraAsync(proveedor, (producto, 5));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (producto, 6)));

        await AfirmarExistenciaAsync(producto, 25);
    }

    [Fact]
    public async Task Devolucion_DeProductoNoIncluidoEnLaCompra_SeRechaza()
    {
        var comprado = await CrearProductoAsync();
        var otro = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((otro, 5));
        var compra = await CompraAsync(proveedor, (comprado, 5));

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (comprado, 1), (otro, 1)));

        Assert.Contains("no forma parte de la compra", error.Message);
        await AfirmarExistenciaAsync(comprado, 5);
        await AfirmarExistenciaAsync(otro, 5);
    }

    [Fact]
    public async Task Devolucion_RequiereUnidadesDisponibles()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));
        await SalidaAsync((producto, 8));

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (producto, 5)));

        Assert.Contains("solo tiene 2", error.Message);
        await AfirmarExistenciaAsync(producto, 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Devolucion_ConCantidadCeroONegativa_SeRechaza(int cantidad)
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (producto, cantidad)));
        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task Devolucion_ConProductosRepetidosOSinCantidades_SeRechaza()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (producto, 1), (producto, 1)));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (producto, null)));
        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task Devolucion_PermiteProductoYProveedorInactivos()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));
        await CambiarEstadoProductoAsync(producto, false);
        await CambiarEstadoProveedorAsync(proveedor, false);

        await DevolucionAsync(compra, (producto, 3));

        await AfirmarExistenciaAsync(producto, 7);
    }

    [Fact]
    public async Task Devolucion_SoloDesdeUnaCompraVigente()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var inicial = await InventarioInicialAsync((producto, 10));
        var compra = await CompraAsync(proveedor, (producto, 5));
        await AnularAsync(compra);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(inicial, (producto, 1)));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => DevolucionAsync(compra, (producto, 1)));
        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task Devolucion_MotivoObligatorioYMaximo300()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));

        foreach (var motivo in new[] { "", new string('M', 301) })
            await Assert.ThrowsAsync<ReglaNegocioException>(() =>
                ConServicioAsync<ServicioDevoluciones, int>(s => s.RegistrarAsync(new DevolucionViewModel
                {
                    ClaveOperacion = Guid.NewGuid(), CompraId = compra, Motivo = motivo,
                    Lineas = [new LineaDevolucionViewModel { ProductoId = producto, Cantidad = 1 }]
                }, Bd.Encargado)));
        await AfirmarExistenciaAsync(producto, 10);
    }

    // ---------- Ajustes (RF-018) ----------

    [Fact]
    public async Task Ajuste_DeDisminucion_ConteoFisico()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));

        var ajuste = await AjusteAsync(Bd.Administrador, producto, TipoAjuste.Disminucion, 2);

        await AfirmarExistenciaAsync(producto, 8); // registrada 10, conteo físico 8
        var movimiento = await MovimientoAsync(ajuste);
        Assert.Equal(TipoMovimiento.Ajuste, movimiento.TipoMovimiento);
        Assert.Equal(-1, Assert.Single(movimiento.Detalles).EfectoInventario);
        Assert.Equal(2, await ContarMovimientosAsync(producto)); // el inventario inicial se conserva
    }

    [Fact]
    public async Task Ajuste_DeAumento_YConProductoInactivo()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 3));
        await CambiarEstadoProductoAsync(producto, false);

        await AjusteAsync(Bd.Administrador, producto, TipoAjuste.Aumento, 4);

        await AfirmarExistenciaAsync(producto, 7);
    }

    [Fact]
    public async Task Ajuste_QueDejaExistenciasNegativas_SeRechaza()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 3));

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => AjusteAsync(Bd.Administrador, producto, TipoAjuste.Disminucion, 4));

        Assert.Contains("negativas", error.Message);
        await AfirmarExistenciaAsync(producto, 3);
    }

    [Fact]
    public async Task Ajuste_SoloAdministrador()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 5));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => AjusteAsync(Bd.Encargado, producto, TipoAjuste.Aumento, 1));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => AjusteAsync(Bd.Consulta, producto, TipoAjuste.Aumento, 1));

        await AfirmarExistenciaAsync(producto, 5);
    }

    [Fact]
    public async Task Ajuste_ValidaCantidadYJustificacion()
    {
        var producto = await CrearProductoAsync();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => AjusteAsync(Bd.Administrador, producto, TipoAjuste.Aumento, 0));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioAjustes, int>(s => s.RegistrarAsync(new AjusteViewModel
            {
                ClaveOperacion = Guid.NewGuid(), ProductoId = producto, Tipo = TipoAjuste.Aumento, Cantidad = 1,
                Justificacion = new string('J', 301)
            }, Bd.Administrador)));
        await AfirmarExistenciaAsync(producto, 0);
    }

    // ---------- Anulaciones (RF-019) ----------

    [Fact]
    public async Task Anulacion_CreaReversion_MarcaOriginal_YConservaAmbos()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((producto, 5));
        var compra = await CompraAsync(proveedor, (producto, 10));

        var anulacionId = await AnularAsync(compra);

        await AfirmarExistenciaAsync(producto, 5); // el saldo reconstruido cuenta original + reversión
        var original = await MovimientoAsync(compra);
        var anulacion = await MovimientoAsync(anulacionId);
        Assert.Equal(EstadoMovimiento.Anulado, original.Estado);
        Assert.Equal(TipoMovimiento.Anulacion, anulacion.TipoMovimiento);
        Assert.Equal(EstadoMovimiento.Vigente, anulacion.Estado);
        Assert.Equal(compra, anulacion.MovimientoAnuladoId);
        Assert.Equal(Bd.AdministradorId, anulacion.UsuarioId);
        var detalleOriginal = Assert.Single(original.Detalles);
        var detalleAnulacion = Assert.Single(anulacion.Detalles);
        Assert.Equal(detalleOriginal.Cantidad, detalleAnulacion.Cantidad);
        Assert.Equal(-detalleOriginal.EfectoInventario, detalleAnulacion.EfectoInventario);
    }

    [Fact]
    public async Task Anulacion_DeMovimientoYaAnuladoODeUnaAnulacion_SeRechaza()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var salida = await SalidaAsync((producto, 2));
        var anulacion = await AnularAsync(salida);

        var yaAnulado = await Assert.ThrowsAsync<ReglaNegocioException>(() => AnularAsync(salida));
        var deAnulacion = await Assert.ThrowsAsync<ReglaNegocioException>(() => AnularAsync(anulacion));

        Assert.Contains("ya está anulado", yaAnulado.Message);
        Assert.Contains("No se puede anular una anulación", deAnulacion.Message);
        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task Anulacion_QueProduceExistenciasNegativas_SeRechaza()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));
        await SalidaAsync((producto, 8));

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => AnularAsync(compra));

        Assert.Contains("negativas", error.Message);
        await AfirmarExistenciaAsync(producto, 2);
        Assert.Equal(EstadoMovimiento.Vigente, (await MovimientoAsync(compra)).Estado);
    }

    [Fact]
    public async Task Anulacion_SoloAdministrador()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var salida = await SalidaAsync((producto, 2));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => AnularAsync(salida, Bd.Encargado));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => AnularAsync(salida, Bd.Consulta));

        await AfirmarExistenciaAsync(producto, 8);
        Assert.Equal(EstadoMovimiento.Vigente, (await MovimientoAsync(salida)).Estado);
    }

    [Fact]
    public async Task Anulacion_MotivoObligatorio()
    {
        var producto = await CrearProductoAsync();
        var inicial = await InventarioInicialAsync((producto, 1));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioAnulaciones, int>(s => s.AnularAsync(new AnulacionViewModel
            {
                ClaveOperacion = Guid.NewGuid(), MovimientoId = inicial, Motivo = " "
            }, Bd.Administrador)));
        await AfirmarExistenciaAsync(producto, 1);
    }

    [Fact]
    public async Task Anulacion_DeCompraConDevolucionesVigentes_SeRechaza_YLuegoDeAnularLaDevolucionSePermite()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (producto, 10));
        var devolucion = await DevolucionAsync(compra, (producto, 10));
        await AfirmarExistenciaAsync(producto, 0);

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => AnularAsync(compra));
        Assert.Contains("devoluciones vigentes", error.Message);

        // Anular la devolución devuelve las unidades y restablece la cantidad pendiente.
        await AnularAsync(devolucion);
        await AfirmarExistenciaAsync(producto, 10);
        await DevolucionAsync(compra, (producto, 3));
        await AfirmarExistenciaAsync(producto, 7);
        var devolucion2 = await ConDbAsync(db => db.Movimientos
            .Where(m => m.CompraOrigenId == compra && m.Estado == EstadoMovimiento.Vigente).Select(m => m.MovimientoId).SingleAsync());
        await AnularAsync(devolucion2);
        await AfirmarExistenciaAsync(producto, 10);

        // Sin devoluciones vigentes, la compra puede anularse.
        await AnularAsync(compra);
        await AfirmarExistenciaAsync(producto, 0);
    }

    [Fact]
    public async Task Anulacion_DeMovimientoConProductoInactivo_SePermite()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var salida = await SalidaAsync((producto, 4));
        await CambiarEstadoProductoAsync(producto, false);

        await AnularAsync(salida);

        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task Anulacion_DeAjuste_RevierteElEfecto()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var ajuste = await AjusteAsync(Bd.Administrador, producto, TipoAjuste.Disminucion, 2);

        await AnularAsync(ajuste);

        await AfirmarExistenciaAsync(producto, 10);
    }
}
