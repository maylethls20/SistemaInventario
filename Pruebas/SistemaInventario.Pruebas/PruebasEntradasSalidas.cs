using Microsoft.EntityFrameworkCore;
using SistemaInventario.Models.Enums;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public class PruebasEntradasSalidas(BaseDatosPruebas bd) : PruebasMovimientosBase(bd)
{
    [Fact]
    public async Task Compra_SumaExistencias_YGuardaFechaResponsableYAuditoria()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((producto, 5));
        var antes = DateTime.UtcNow.AddSeconds(-5);

        var compraId = await CompraAsync(proveedor, (producto, 10));

        await AfirmarExistenciaAsync(producto, 15); // 5 + 10 = 15
        var compra = await MovimientoAsync(compraId);
        Assert.Equal(TipoMovimiento.Compra, compra.TipoMovimiento);
        Assert.Equal(EstadoMovimiento.Vigente, compra.Estado);
        Assert.Equal(Bd.EncargadoId, compra.UsuarioId);
        Assert.Equal(proveedor, compra.ProveedorId);
        Assert.InRange(compra.FechaRegistro, antes, DateTime.UtcNow.AddSeconds(5));
        var detalle = Assert.Single(compra.Detalles);
        Assert.Equal(10, detalle.Cantidad);
        Assert.Equal(1, detalle.EfectoInventario);
        var auditado = await ConDbAsync(db => db.RegistrosAuditoria.AnyAsync(a =>
            a.Accion == "RegistroCompra" && a.RegistroAfectadoId == compraId.ToString() && a.UsuarioId == Bd.EncargadoId));
        Assert.True(auditado);
    }

    [Fact]
    public async Task Compra_ConVariosProductos_SumaCadaUno()
    {
        var a = await CrearProductoAsync();
        var b = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();

        await CompraAsync(proveedor, (a, 3), (b, 7));

        await AfirmarExistenciaAsync(a, 3);
        await AfirmarExistenciaAsync(b, 7);
    }

    [Fact]
    public async Task Salida_DescuentaExistencias_YRechazaSiNoAlcanza()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));

        await SalidaAsync((producto, 3));
        await AfirmarExistenciaAsync(producto, 7); // 10 - 3 = 7

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => SalidaAsync((producto, 8)));
        Assert.Contains("solo tiene 7", error.Message);
        await AfirmarExistenciaAsync(producto, 7);
    }

    [Fact]
    public async Task Salida_DeOnceConDiezDisponibles_SeRechazaYConservaDiez()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => SalidaAsync((producto, 11)));

        await AfirmarExistenciaAsync(producto, 10);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-50)]
    public async Task CantidadesCeroONegativas_SeRechazanEnEntradasYSalidas(int cantidad)
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((producto, 10));

        var errorEntrada = await Assert.ThrowsAsync<ReglaNegocioException>(() => CompraAsync(proveedor, (producto, cantidad)));
        var errorSalida = await Assert.ThrowsAsync<ReglaNegocioException>(() => SalidaAsync((producto, cantidad)));

        Assert.Contains("mayor que cero", errorEntrada.Message);
        Assert.Contains("mayor que cero", errorSalida.Message);
        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task CantidadDecimal_NoSePuedeRepresentar_YElViewModelExigeEnteros()
    {
        // La cantidad es int? en el ViewModel: un valor como "2.5" no se enlaza y MVC agrega un error
        // ("El valor '2.5' no es válido para Cantidad. Ingrese un número entero.").
        Assert.Equal(typeof(int?), typeof(LineaMovimientoViewModel).GetProperty(nameof(LineaMovimientoViewModel.Cantidad))!.PropertyType);
        Assert.Equal(typeof(int?), typeof(AjusteViewModel).GetProperty(nameof(AjusteViewModel.Cantidad))!.PropertyType);
        Assert.Equal(typeof(int?), typeof(LineaDevolucionViewModel).GetProperty(nameof(LineaDevolucionViewModel.Cantidad))!.PropertyType);
        Assert.Equal(typeof(int), typeof(SistemaInventario.Models.DetalleMovimiento).GetProperty("Cantidad")!.PropertyType);

        // Una cantidad ausente (lo que queda tras un decimal inválido) también se rechaza en el servicio.
        var producto = await CrearProductoAsync();
        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioSalidas, int>(s => s.RegistrarAsync(new SalidaViewModel
            {
                ClaveOperacion = Guid.NewGuid(),
                Motivo = "Prueba",
                Lineas = [new LineaMovimientoViewModel { ProductoId = producto, Cantidad = null }]
            }, Bd.Encargado)));
        Assert.Contains("ingrese la cantidad", error.Message);
    }

    [Fact]
    public async Task ProductosRepetidos_SeRechazan()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((producto, 10));

        var errorEntrada = await Assert.ThrowsAsync<ReglaNegocioException>(() => CompraAsync(proveedor, (producto, 1), (producto, 2)));
        var errorSalida = await Assert.ThrowsAsync<ReglaNegocioException>(() => SalidaAsync((producto, 1), (producto, 2)));

        Assert.Contains("repetido", errorEntrada.Message);
        Assert.Contains("repetido", errorSalida.Message);
        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task Salida_SiUnaFilaFalla_SeRechazaCompletaEIdentificaElProducto()
    {
        var suficiente = await CrearProductoAsync();
        var insuficiente = await CrearProductoAsync();
        await InventarioInicialAsync((suficiente, 10), (insuficiente, 2));
        var codigo = await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == insuficiente).Select(p => p.Codigo).SingleAsync());
        var movimientosAntes = await ContarMovimientosAsync(suficiente);

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => SalidaAsync((suficiente, 4), (insuficiente, 5)));

        Assert.Contains(codigo, error.Message);
        await AfirmarExistenciaAsync(suficiente, 10);
        await AfirmarExistenciaAsync(insuficiente, 2);
        Assert.Equal(movimientosAntes, await ContarMovimientosAsync(suficiente));
    }

    [Fact]
    public async Task Entrada_SiUnaFilaFalla_SeRechazaCompleta()
    {
        var activo = await CrearProductoAsync();
        var inactivo = await CrearProductoAsync(activo: false);
        var proveedor = await CrearProveedorAsync();

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => CompraAsync(proveedor, (activo, 5), (inactivo, 5)));

        Assert.Contains("inactivo", error.Message);
        await AfirmarExistenciaAsync(activo, 0);
        Assert.Equal(0, await ContarMovimientosAsync(activo));
    }

    [Fact]
    public async Task Salida_DeProductoInactivo_SeRechaza()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 5));
        await CambiarEstadoProductoAsync(producto, false);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => SalidaAsync((producto, 1)));
        await AfirmarExistenciaAsync(producto, 5);
    }

    [Fact]
    public async Task Compra_RequiereProveedorActivo()
    {
        var producto = await CrearProductoAsync();
        var inactivo = await CrearProveedorAsync(activo: false);

        var sinProveedor = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioEntradas, int>(s => s.RegistrarAsync(new EntradaViewModel
            {
                ClaveOperacion = Guid.NewGuid(), Tipo = TipoMovimiento.Compra, Referencia = "F-1", Lineas = Lineas((producto, 1))
            }, Bd.Encargado)));
        var conInactivo = await Assert.ThrowsAsync<ReglaNegocioException>(() => CompraAsync(inactivo, (producto, 1)));

        Assert.Contains("proveedor", sinProveedor.Message);
        Assert.Contains("inactivo", conInactivo.Message);
        await AfirmarExistenciaAsync(producto, 0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Entrada_RequiereReferencia(string? referencia)
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioEntradas, int>(s => s.RegistrarAsync(new EntradaViewModel
            {
                ClaveOperacion = Guid.NewGuid(), Tipo = TipoMovimiento.Compra, ProveedorId = proveedor,
                Referencia = referencia, Lineas = Lineas((producto, 1))
            }, Bd.Encargado)));
    }

    [Fact]
    public async Task Entrada_RechazaReferenciaDeMasDe100Caracteres_YSalidaMotivoDeMasDe200()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioEntradas, int>(s => s.RegistrarAsync(new EntradaViewModel
            {
                ClaveOperacion = Guid.NewGuid(), Tipo = TipoMovimiento.Compra, ProveedorId = proveedor,
                Referencia = new string('R', 101), Lineas = Lineas((producto, 1))
            }, Bd.Encargado)));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioSalidas, int>(s => s.RegistrarAsync(new SalidaViewModel
            {
                ClaveOperacion = Guid.NewGuid(), Motivo = new string('M', 201), Lineas = Lineas((producto, 1))
            }, Bd.Encargado)));
    }

    [Fact]
    public async Task Entrada_RechazaTiposQueNoSonEntradas()
    {
        var producto = await CrearProductoAsync();
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioEntradas, int>(s => s.RegistrarAsync(new EntradaViewModel
            {
                ClaveOperacion = Guid.NewGuid(), Tipo = TipoMovimiento.Salida, Referencia = "X", Lineas = Lineas((producto, 1))
            }, Bd.Encargado)));
    }

    [Fact]
    public async Task InventarioInicial_SoloUnoVigente_YAntesDeOtrosMovimientos()
    {
        var producto = await CrearProductoAsync();
        var conCompra = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();

        await InventarioInicialAsync((producto, 4));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => InventarioInicialAsync((producto, 4)));

        await CompraAsync(proveedor, (conCompra, 2));
        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => InventarioInicialAsync((conCompra, 3)));
        Assert.Contains("antes de cualquier otro movimiento", error.Message);

        await AfirmarExistenciaAsync(producto, 4);
        await AfirmarExistenciaAsync(conCompra, 2);
    }

    [Fact]
    public async Task InventarioInicial_Anulado_SinOtrosMovimientos_PuedeRegistrarseNuevamente()
    {
        var producto = await CrearProductoAsync();
        var inicial = await InventarioInicialAsync((producto, 6));
        await AnularAsync(inicial);
        await AfirmarExistenciaAsync(producto, 0);

        await InventarioInicialAsync((producto, 8));

        await AfirmarExistenciaAsync(producto, 8);
    }

    [Fact]
    public async Task InventarioInicial_Anulado_ConOtrosMovimientos_NoPuedeRegistrarseNuevamente()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var inicial = await InventarioInicialAsync((producto, 6));
        await CompraAsync(proveedor, (producto, 2));
        await AnularAsync(inicial);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => InventarioInicialAsync((producto, 8)));
        await AfirmarExistenciaAsync(producto, 2);
    }

    [Fact]
    public async Task UsuarioDeConsulta_NoPuedeRegistrarEntradasNiSalidas()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => CompraComoAsync(Bd.Consulta, proveedor, (producto, 1)));
        Assert.Contains("autorización", error.Message);
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            ConServicioAsync<ServicioSalidas, int>(s => s.RegistrarAsync(new SalidaViewModel
            {
                ClaveOperacion = Guid.NewGuid(), Motivo = "X", Lineas = Lineas((producto, 1))
            }, Bd.Consulta)));
        await AfirmarExistenciaAsync(producto, 0);
    }

    [Fact]
    public async Task Administrador_PuedeRegistrarEntradas()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();

        await CompraComoAsync(Bd.Administrador, proveedor, (producto, 1));

        await AfirmarExistenciaAsync(producto, 1);
    }
}
