using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Controllers;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Consultas;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class PruebasConsultasMovimientos(BaseDatosPruebas bd) : PruebasMovimientosBase(bd)
{
    private static readonly DateOnly Dia = new(2026, 11, 20);
    private static DateTime Inicio => Dia.ToDateTime(TimeOnly.MinValue).AddHours(6);
    private Task FechaAsync(int id, DateTime fecha) => ConDbAsync(db => db.Movimientos.Where(m => m.MovimientoId == id)
        .ExecuteUpdateAsync(s => s.SetProperty(m => m.FechaRegistro, fecha)));
    private Task HistorialAsync(HistorialViewModel m) => ConServicioAsync<ServicioConsultasMovimientos, bool>(async s => { await s.HistorialAsync(m); return true; });
    private Task ReporteAsync(ReporteMovimientosViewModel m) => ConServicioAsync<ServicioConsultasMovimientos, bool>(async s => { await s.ReporteAsync(m); return true; });
    private Task ComprasAsync(ConsultaComprasViewModel m) => ConServicioAsync<ServicioConsultasMovimientos, bool>(async s => { await s.ComprasAsync(m); return true; });
    private Task<DetalleCompraConsulta?> CompraDetalleAsync(int id) => ConServicioAsync<ServicioConsultasMovimientos, DetalleCompraConsulta?>(s => s.CompraAsync(id));

    [Fact]
    public async Task Historial_conserva_original_anulado_reversion_responsable_y_producto_inactivo()
    {
        var p = await CrearProductoAsync();
        await InventarioInicialAsync((p, 10));
        var salida = await SalidaAsync((p, 3));
        var anulacion = await AnularAsync(salida);
        await CambiarEstadoProductoAsync(p, false);
        var m = new HistorialViewModel { ProductoId = p };
        await HistorialAsync(m);
        Assert.Equal(3, m.Total);
        Assert.All(m.Filas, f => { Assert.Equal(p, f.ProductoId); Assert.NotEmpty(f.Responsable); });
        Assert.Contains(m.Filas, f => f.Id == salida && f.Estado == EstadoMovimiento.Anulado && f.Efecto == -1);
        Assert.Contains(m.Filas, f => f.Id == anulacion && f.MovimientoAnuladoId == salida && f.Efecto == 1);
        Assert.Equal(10, await ExistenciaAsync(p));
    }

    [Fact]
    public async Task Rango_de_un_dia_incluye_ambos_extremos_locales_y_excluye_dias_adyacentes()
    {
        var p = await CrearProductoAsync();
        var inicial = await InventarioInicialAsync((p, 10));
        var salida1 = await SalidaAsync((p, 1));
        var salida2 = await SalidaAsync((p, 1));
        var salida3 = await SalidaAsync((p, 1));
        await FechaAsync(inicial, Inicio.AddTicks(-1));
        await FechaAsync(salida1, Inicio);
        await FechaAsync(salida2, Inicio.AddDays(1).AddTicks(-1));
        await FechaAsync(salida3, Inicio.AddDays(1));
        var m = new HistorialViewModel { ProductoId = p, Desde = Dia, Hasta = Dia };
        await HistorialAsync(m);
        Assert.Equal(new[] { salida2, salida1 }, m.Filas.Select(f => f.Id));
        var r = new ReporteMovimientosViewModel { ProductoId = p, Desde = Dia, Hasta = Dia };
        await ReporteAsync(r);
        var total = Assert.Single(r.Totales);
        Assert.Equal(0, total.Aumentos);
        Assert.Equal(2, total.Disminuciones);
    }

    [Fact]
    public async Task Reporte_cuenta_original_y_anulacion_segun_su_propia_fecha()
    {
        var p = await CrearProductoAsync();
        var inicial = await InventarioInicialAsync((p, 10));
        var salida = await SalidaAsync((p, 3));
        var anulacion = await AnularAsync(salida);
        await FechaAsync(inicial, Inicio.AddDays(-1));
        await FechaAsync(salida, Inicio.AddHours(1));
        await FechaAsync(anulacion, Inicio.AddDays(1));
        var r = new ReporteMovimientosViewModel { ProductoId = p, Desde = Dia, Hasta = Dia };
        await ReporteAsync(r);
        Assert.Equal(-3, Assert.Single(r.Totales).Diferencia);
        Assert.Single(r.Filas);
        r.Hasta = Dia.AddDays(1);
        await ReporteAsync(r);
        var total = Assert.Single(r.Totales);
        Assert.Equal(3, total.Aumentos); Assert.Equal(3, total.Disminuciones); Assert.Equal(0, total.Diferencia);
        r.Tipo = TipoMovimiento.Salida;
        await ReporteAsync(r);
        Assert.Equal(-3, Assert.Single(r.Totales).Diferencia);
        Assert.All(r.Filas, f => Assert.Equal(TipoMovimiento.Salida, f.Tipo));
    }

    [Fact]
    public async Task Reporte_varios_productos_no_duplica_y_totales_no_se_limitan_a_la_pagina()
    {
        var p = await CrearProductoAsync();
        var otro = await CrearProductoAsync();
        var inicial = await InventarioInicialAsync((p, 40), (otro, 9));
        await FechaAsync(inicial, Inicio);
        for (var i = 0; i < 26; i++) await FechaAsync(await SalidaAsync((p, 1)), Inicio.AddMinutes(i + 1));
        var r = new ReporteMovimientosViewModel { ProductoId = p, Desde = Dia, Hasta = Dia, Pagina = 2 };
        await ReporteAsync(r);
        Assert.Equal(27, r.Total); Assert.Equal(2, r.Filas.Count);
        var total = Assert.Single(r.Totales);
        Assert.Equal(40, total.Aumentos); Assert.Equal(26, total.Disminuciones);
        r.ProductoId = otro; r.Pagina = 1;
        await ReporteAsync(r);
        Assert.Equal(9, Assert.Single(r.Totales).Diferencia);
        Assert.Single(r.Filas);
    }

    [Fact]
    public async Task Devoluciones_y_sus_anulaciones_aparecen_en_reporte_e_historial()
    {
        var p = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (p, 10));
        var devolucion = await DevolucionAsync(compra, (p, 2));
        var anulacion = await AnularAsync(devolucion);
        await FechaAsync(compra, Inicio.AddDays(-1));
        await FechaAsync(devolucion, Inicio);
        await FechaAsync(anulacion, Inicio.AddHours(1));
        var r = new ReporteMovimientosViewModel { ProductoId = p, Desde = Dia, Hasta = Dia };
        await ReporteAsync(r);
        var total = Assert.Single(r.Totales);
        Assert.Equal(2, total.Aumentos); Assert.Equal(2, total.Disminuciones);
        Assert.Contains(r.Filas, f => f.CompraOrigenId == compra && f.Tipo == TipoMovimiento.DevolucionProveedor);
        Assert.Contains(r.Filas, f => f.MovimientoAnuladoId == devolucion);
    }

    [Fact]
    public async Task Compras_filtra_proveedor_referencia_fechas_e_incluye_anuladas_y_proveedor_inactivo()
    {
        var p = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (p, 10));
        var otra = await CompraAsync(proveedor, (p, 5));
        await ConDbAsync(db => db.Movimientos.Where(m => m.MovimientoId == compra)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReferenciaDocumento, "REF-CONSULTA")));
        await FechaAsync(compra, Inicio); await FechaAsync(otra, Inicio.AddDays(1));
        await AnularAsync(compra);
        await CambiarEstadoProveedorAsync(proveedor, false);
        var m = new ConsultaComprasViewModel { ProveedorId = proveedor, Referencia = "CONSULTA", Desde = Dia, Hasta = Dia };
        await ComprasAsync(m);
        var fila = Assert.Single(m.Filas);
        Assert.Equal(compra, fila.Id); Assert.Equal(EstadoMovimiento.Anulado, fila.Estado);
        Assert.NotEmpty(fila.Responsable); Assert.Equal(10, fila.Recibidas);
        var detalle = await CompraDetalleAsync(compra);
        Assert.NotNull(detalle); Assert.Equal(10, Assert.Single(detalle.Lineas).Recibidas);
    }

    [Fact]
    public async Task Detalle_compra_conserva_recibidas_y_cuenta_solo_devoluciones_vigentes_por_producto()
    {
        var p = await CrearProductoAsync(); var otro = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var compra = await CompraAsync(proveedor, (p, 10), (otro, 5));
        var devolucion = await DevolucionAsync(compra, (p, 2));
        await DevolucionAsync(compra, (p, 1), (otro, 3));
        var d = await CompraDetalleAsync(compra);
        Assert.NotNull(d); Assert.Equal(15, d.Compra.Recibidas); Assert.Equal(6, d.Compra.Devueltas);
        await AnularAsync(devolucion);
        d = await CompraDetalleAsync(compra);
        Assert.NotNull(d); Assert.Equal(15, d.Compra.Recibidas); Assert.Equal(4, d.Compra.Devueltas);
        Assert.Equal(1, d.Lineas.Single(l => l.ProductoId == p).Devueltas);
        Assert.Equal(3, d.Lineas.Single(l => l.ProductoId == otro).Devueltas);
        Assert.Null(await CompraDetalleAsync(devolucion));
        var m = new ConsultaComprasViewModel { ProveedorId = proveedor };
        await ComprasAsync(m);
        Assert.Equal(4, Assert.Single(m.Filas).Devueltas);
    }

    [Fact]
    public async Task Consulta_sin_resultados_no_modifica_existencias_y_pagina_excesiva_se_ajusta()
    {
        var p = await CrearProductoAsync();
        var m = new HistorialViewModel { ProductoId = p, Pagina = int.MaxValue };
        await HistorialAsync(m);
        Assert.True(m.Consultado); Assert.Empty(m.Filas); Assert.Equal(1, m.Pagina);
        Assert.Equal(0, await ExistenciaAsync(p));
        Assert.Null(await CompraDetalleAsync(int.MaxValue));
    }

    [Theory]
    [InlineData("sin-producto")]
    [InlineData("producto-inexistente")]
    [InlineData("fechas-invertidas")]
    [InlineData("sin-fechas-reporte")]
    [InlineData("tipo-invalido")]
    [InlineData("fecha-extrema")]
    [InlineData("pagina-invalida")]
    [InlineData("proveedor-inexistente")]
    [InlineData("referencia-larga")]
    public async Task Filtros_invalidos_se_rechazan_en_servicio(string caso)
    {
        Task Accion() => caso switch
        {
            "sin-producto" => HistorialAsync(new()),
            "producto-inexistente" => HistorialAsync(new() { ProductoId = int.MaxValue }),
            "fechas-invertidas" => ComprasAsync(new() { Desde = Dia.AddDays(1), Hasta = Dia }),
            "sin-fechas-reporte" => ReporteAsync(new()),
            "tipo-invalido" => ReporteAsync(new() { Desde = Dia, Hasta = Dia, Tipo = (TipoMovimiento)100 }),
            "fecha-extrema" => ComprasAsync(new() { Hasta = DateOnly.MaxValue }),
            "pagina-invalida" => ComprasAsync(new() { Pagina = 0 }),
            "proveedor-inexistente" => ComprasAsync(new() { ProveedorId = int.MaxValue }),
            _ => ComprasAsync(new() { Referencia = new string('x', 101) })
        };
        await Assert.ThrowsAsync<ReglaNegocioException>(Accion);
    }

    [Theory]
    [InlineData(typeof(HistorialController), PermisosSistema.ConsultarHistorial)]
    [InlineData(typeof(ReportesController), PermisosSistema.ConsultarReportes)]
    [InlineData(typeof(ComprasController), PermisosSistema.ConsultarCompras)]
    public async Task Controladores_exigen_politica_y_consulta_no_puede_acceder_a_compras(Type controlador, string permiso)
    {
        var atributo = Assert.Single(controlador.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(permiso, atributo.Policy);
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var autorizacion = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        Assert.True((await autorizacion.AuthorizeAsync(Bd.Administrador, permiso)).Succeeded);
        Assert.True((await autorizacion.AuthorizeAsync(Bd.Encargado, permiso)).Succeeded);
        Assert.Equal(permiso != PermisosSistema.ConsultarCompras, (await autorizacion.AuthorizeAsync(Bd.Consulta, permiso)).Succeeded);
    }
}
