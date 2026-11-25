using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Data;
using SistemaInventario.Models.Enums;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class PruebasProveedorConcurrente(BaseDatosPruebas bd) : PruebasMovimientosBase(bd)
{
    [Fact]
    public async Task Compra_ImpideDesactivarProveedorEntreValidacionYConfirmacion()
    {
        var producto = await CrearProductoAsync();
        var proveedor = await CrearProveedorAsync();
        var cadena = await ConDbAsync(db => Task.FromResult(db.Database.GetConnectionString()!));
        var pausa = new PausaAntesDeProductos();
        await using var scope = Bd.Servicios.CreateAsyncScope();
        await using var dbCompra = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(cadena).AddInterceptors(pausa).Options);
        var operacion = new OperacionInventario(dbCompra, scope.ServiceProvider.GetRequiredService<IAuthorizationService>());
        var servicio = new ServicioEntradas(dbCompra, new NucleoMovimientos(dbCompra, operacion));

        var registro = servicio.RegistrarAsync(new EntradaViewModel
        {
            ClaveOperacion = Guid.NewGuid(), Tipo = TipoMovimiento.Compra,
            ProveedorId = proveedor, Referencia = "Compra concurrente", Lineas = Lineas((producto, 3))
        }, Bd.Encargado);

        Exception? rechazo;
        try
        {
            // El proveedor ya se leyó y validó. La compra aún no modifica las existencias.
            await pausa.Validado.Task.WaitAsync(TimeSpan.FromSeconds(15));
            await using var conexion = new SqlConnection(cadena);
            await conexion.OpenAsync();
            await using var comando = conexion.CreateCommand();
            comando.CommandText = "SET LOCK_TIMEOUT 0; UPDATE dbo.Proveedores SET Activo = 0 WHERE ProveedorId = @id;";
            comando.Parameters.AddWithValue("@id", proveedor);
            // La respuesta de SQL comprueba el bloqueo sin depender de esperas temporizadas.
            rechazo = await Record.ExceptionAsync(async () => { await comando.ExecuteNonQueryAsync(); });
        }
        finally
        {
            pausa.Continuar.TrySetResult(true);
            await registro.WaitAsync(TimeSpan.FromSeconds(15));
        }

        Assert.Equal(1222, Assert.IsType<SqlException>(rechazo).Number);
        await AfirmarExistenciaAsync(producto, 3);
        Assert.True(await ConDbAsync(db => db.Proveedores.Where(p => p.ProveedorId == proveedor).Select(p => p.Activo).SingleAsync()));

        // Tras el commit, la desactivación vuelve a estar permitida.
        await CambiarEstadoProveedorAsync(proveedor, false);
        Assert.False(await ConDbAsync(db => db.Proveedores.Where(p => p.ProveedorId == proveedor).Select(p => p.Activo).SingleAsync()));
    }

    private sealed class PausaAntesDeProductos : DbCommandInterceptor
    {
        public TaskCompletionSource<bool> Validado { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Continuar { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int usada;

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("[Productos]") && command.CommandText.Contains("UPDLOCK")
                && Interlocked.CompareExchange(ref usada, 1, 0) == 0)
            {
                Validado.TrySetResult(true);
                await Continuar.Task.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
            }
            return result;
        }
    }
}
