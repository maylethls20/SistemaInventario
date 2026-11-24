using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Controllers;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public class PruebasIntegridadConcurrencia(BaseDatosPruebas bd) : PruebasMovimientosBase(bd)
{
    private static async Task<bool[]> EnParaleloAsync(int veces, Func<Task> accion)
    {
        using var inicio = new ManualResetEventSlim(false);
        var tareas = Enumerable.Range(0, veces).Select(_ => Task.Run(async () =>
        {
            inicio.Wait();
            try { await accion(); return true; }
            catch (ReglaNegocioException) { return false; }
            catch (OperacionDuplicadaException) { return false; }
        })).ToArray();
        inicio.Set();
        return await Task.WhenAll(tareas);
    }

    [Fact]
    public async Task SalidasSimultaneas_NoConsumenLasMismasUnidades()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));

        var resultados = await EnParaleloAsync(5, () => SalidaAsync((producto, 7)));

        Assert.Equal(1, resultados.Count(r => r));
        await AfirmarExistenciaAsync(producto, 3);
    }

    [Fact]
    public async Task SalidasSimultaneasCruzadas_ConVariosProductos_MantienenSaldosCorrectos()
    {
        var a = await CrearProductoAsync();
        var b = await CrearProductoAsync();
        await InventarioInicialAsync((a, 100), (b, 100));

        // Órdenes de productos opuestos: el bloqueo ordenado evita interbloqueos.
        var resultados = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Task.Run(async () =>
        {
            try
            {
                if (i % 2 == 0) await SalidaAsync((a, 5), (b, 5));
                else await SalidaAsync((b, 5), (a, 5));
                return true;
            }
            catch (ReglaNegocioException) { return false; }
        })));

        var exitosas = resultados.Count(r => r);
        Assert.True(exitosas >= 8, $"Se esperaban al menos 8 salidas exitosas y hubo {exitosas}.");
        await AfirmarExistenciaAsync(a, 100 - 5 * exitosas);
        await AfirmarExistenciaAsync(b, 100 - 5 * exitosas);
    }

    [Fact]
    public async Task DevolucionesSimultaneas_NoSuperanLaCantidadPendiente()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((producto, 50));
        var compra = await CompraAsync(proveedor, (producto, 10));

        var resultados = await EnParaleloAsync(4, () => DevolucionAsync(compra, (producto, 6)));

        Assert.Equal(1, resultados.Count(r => r));
        await AfirmarExistenciaAsync(producto, 54);
    }

    [Fact]
    public async Task AnulacionesSimultaneas_DelMismoMovimiento_SoloUnaSeAplica()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var salida = await SalidaAsync((producto, 4));

        var resultados = await EnParaleloAsync(5, () => AnularAsync(salida));

        Assert.Equal(1, resultados.Count(r => r));
        await AfirmarExistenciaAsync(producto, 10);
        var anulaciones = await ConDbAsync(db => db.Movimientos.CountAsync(m => m.MovimientoAnuladoId == salida));
        Assert.Equal(1, anulaciones);
    }

    [Fact]
    public async Task Reenvio_ConLaMismaClave_NoDuplicaElEfecto()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var clave = Guid.NewGuid();

        await SalidaConClaveAsync(clave, (producto, 3));
        await Assert.ThrowsAsync<OperacionDuplicadaException>(() => SalidaConClaveAsync(clave, (producto, 3)));

        await AfirmarExistenciaAsync(producto, 7);
        Assert.Equal(1, await ConDbAsync(db => db.Movimientos.CountAsync(m => m.ClaveOperacion == clave)));
    }

    [Fact]
    public async Task EnviosSimultaneos_DelMismoFormulario_SoloSeRegistraUno()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var clave = Guid.NewGuid();

        var resultados = await EnParaleloAsync(5, () => SalidaConClaveAsync(clave, (producto, 2)));

        Assert.Equal(1, resultados.Count(r => r));
        await AfirmarExistenciaAsync(producto, 8);
    }

    [Fact]
    public async Task ReenvioDeAnulacion_NoAnulaDosVeces()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));
        var salida = await SalidaAsync((producto, 1));
        var clave = Guid.NewGuid();

        await AnularAsync(salida, clave: clave);
        await Assert.ThrowsAsync<OperacionDuplicadaException>(() => AnularAsync(salida, clave: clave));

        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task FormularioSinClave_SeRechaza()
    {
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 10));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => SalidaConClaveAsync(Guid.Empty, (producto, 1)));
        await AfirmarExistenciaAsync(producto, 10);
    }

    [Fact]
    public async Task FallaAlGuardarLaAuditoria_RevierteTodaLaOperacion()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        await InventarioInicialAsync((producto, 10));
        var compra = await CompraAsync(proveedor, (producto, 5));
        var movimientosAntes = await ConDbAsync(db => db.Movimientos.CountAsync());
        var auditoriaAntes = await ConDbAsync(db => db.RegistrosAuditoria.CountAsync());

        Bd.Interruptor.Fallar = true;
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => SalidaAsync((producto, 4)));
            await Assert.ThrowsAsync<InvalidOperationException>(() => AnularAsync(compra));
            await Assert.ThrowsAsync<InvalidOperationException>(() => AjusteAsync(Bd.Administrador, producto, TipoAjuste.Aumento, 1));
        }
        finally
        {
            Bd.Interruptor.Fallar = false;
        }

        await AfirmarExistenciaAsync(producto, 15);
        Assert.Equal(movimientosAntes, await ConDbAsync(db => db.Movimientos.CountAsync()));
        Assert.Equal(auditoriaAntes, await ConDbAsync(db => db.RegistrosAuditoria.CountAsync()));
        Assert.Equal(EstadoMovimiento.Vigente, (await MovimientoAsync(compra)).Estado);
    }

    [Fact]
    public async Task SaldosPersistidos_CoincidenConLosDetallesEnTodaLaBase()
    {
        // Comprobación global en SQL Server: la existencia guardada de cada producto es igual a la
        // suma de Cantidad × EfectoInventario de todos sus detalles (vigentes, anulados y anulaciones).
        var producto = await CrearProductoAsync();
        await InventarioInicialAsync((producto, 3));

        var diferencias = await ConDbAsync(db => db.Productos
            .Where(p => p.ExistenciaActual != db.DetallesMovimiento
                .Where(d => d.ProductoId == p.ProductoId)
                .Sum(d => d.Cantidad * d.EfectoInventario))
            .Select(p => p.Codigo)
            .ToListAsync());

        Assert.Empty(diferencias);
    }

    // ---------- Seguridad de los controladores ----------

    public static TheoryData<Type, string> Controladores => new()
    {
        { typeof(EntradasController), PermisosSistema.RegistrarEntradas },
        { typeof(SalidasController), PermisosSistema.RegistrarSalidas },
        { typeof(DevolucionesController), PermisosSistema.RegistrarDevoluciones },
        { typeof(AjustesController), PermisosSistema.RegistrarAjustes },
        { typeof(AnulacionesController), PermisosSistema.AnularMovimientos }
    };

    [Theory]
    [MemberData(nameof(Controladores))]
    public void Controladores_ExigenLaPoliticaYAntifalsificacion_YNoPermitenEditarNiBorrar(Type controlador, string politica)
    {
        var autorizacion = controlador.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(autorizacion);
        Assert.Equal(politica, autorizacion.Policy);

        var acciones = controlador.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var posts = acciones.Where(a => a.GetCustomAttribute<HttpPostAttribute>() is not null).ToList();
        Assert.NotEmpty(posts);
        Assert.All(posts, a => Assert.NotNull(a.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>()));
        Assert.DoesNotContain(acciones, a => a.Name.Contains("Eliminar") || a.Name.Contains("Borrar")
            || a.Name.Contains("Delete") || a.Name.Contains("Editar"));
    }

    [Fact]
    public void AjustesYAnulaciones_SonExclusivosDelAdministrador()
    {
        Assert.DoesNotContain(PermisosSistema.RegistrarAjustes, PermisosInicialesRoles.ObtenerPermisos(RolesSistema.EncargadoInventario));
        Assert.DoesNotContain(PermisosSistema.AnularMovimientos, PermisosInicialesRoles.ObtenerPermisos(RolesSistema.EncargadoInventario));
        foreach (var permiso in new[] { PermisosSistema.RegistrarEntradas, PermisosSistema.RegistrarSalidas, PermisosSistema.RegistrarDevoluciones })
        {
            Assert.Contains(permiso, PermisosInicialesRoles.ObtenerPermisos(RolesSistema.EncargadoInventario));
            Assert.Contains(permiso, PermisosInicialesRoles.ObtenerPermisos(RolesSistema.Administrador));
        }
    }
}
