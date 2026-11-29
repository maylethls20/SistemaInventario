using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Productos;
using SistemaInventario.ViewModels.Roles;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class PruebasRequisitosAdministracion(BaseDatosPruebas bd) : PruebasMovimientosBase(bd)
{
    [Theory]
    [InlineData(PermisosSistema.AdministrarUsuarios)]
    [InlineData(PermisosSistema.AdministrarRoles)]
    [InlineData(PermisosSistema.RegistrarAjustes)]
    [InlineData(PermisosSistema.AnularMovimientos)]
    [InlineData(PermisosSistema.ConsultarAuditoria)]
    public async Task Permiso_reservado_no_autoriza_a_otro_rol_aunque_se_asigne_en_la_base(string codigo)
    {
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var rolId = await db.Roles.Where(r => r.Name == RolesSistema.EncargadoInventario)
            .Select(r => r.Id).SingleAsync();
        var permisoId = await db.Permisos.Where(p => p.Codigo == codigo)
            .Select(p => p.PermisoId).SingleAsync();

        // Simula una asignación incorrecta fuera de la pantalla de administración.
        db.RolesPermisos.Add(new RolPermiso { RolId = rolId, PermisoId = permisoId });
        await db.SaveChangesAsync();
        var autorizacion = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        Assert.False((await autorizacion.AuthorizeAsync(Bd.Encargado, codigo)).Succeeded);
        Assert.True((await autorizacion.AuthorizeAsync(Bd.Administrador, codigo)).Succeeded);
        await transaccion.RollbackAsync();
    }

    private static VersionRegistro Versiones(IServiceProvider sp) =>
        new(sp.GetRequiredService<IDataProtectionProvider>());

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SQL_rechaza_producto_con_categoria_o_marca_inexistente(bool categoria)
    {
        var codigo = Guid.NewGuid().ToString("N")[..20];
        await using (var scope = Bd.Servicios.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Productos.Add(new Producto { Codigo = codigo, Nombre = "Relación inválida",
                CategoriaId = categoria ? int.MaxValue : Bd.CategoriaId,
                MarcaId = categoria ? Bd.MarcaId : int.MaxValue });
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal(547, Assert.IsType<Microsoft.Data.SqlClient.SqlException>(error.InnerException).Number);
        }
        Assert.False(await ConDbAsync(db => db.Productos.AnyAsync(p => p.Codigo == codigo)));
    }

    [Fact]
    public async Task Precios_y_minimo_no_cambian_existencias_y_alerta_incluye_el_limite()
    {
        var id = await CrearProductoAsync();
        await InventarioInicialAsync((id, 5));
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var servicio = new ServicioProductos(db, Versiones(sp), sp.GetRequiredService<OperacionInventario>());
        var producto = (await servicio.ObtenerAsync(id))!;
        producto.CostoReferencia = 250; producto.PrecioVenta = 350;
        await servicio.GuardarAsync(producto, Bd.Administrador);
        // Cada formulario se abre en otra solicitud, con los valores ya persistidos por SQL.
        db.ChangeTracker.Clear();
        var minimo = (await servicio.ObtenerMinimoAsync(id))!;
        minimo.ExistenciaMinima = 5;
        await servicio.GuardarMinimoAsync(minimo, Bd.Administrador);
        db.ChangeTracker.Clear();
        Assert.Contains(await servicio.AlertasAsync(), p => p.Id == id);
        minimo = (await servicio.ObtenerMinimoAsync(id))!;
        minimo.ExistenciaMinima = 4;
        await servicio.GuardarMinimoAsync(minimo, Bd.Administrador);
        db.ChangeTracker.Clear();
        Assert.DoesNotContain(await servicio.AlertasAsync(), p => p.Id == id);
        minimo = (await servicio.ObtenerMinimoAsync(id))!;
        minimo.ExistenciaMinima = -1;
        await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.GuardarMinimoAsync(minimo, Bd.Administrador));
        await AfirmarExistenciaAsync(id, 5);
        Assert.Equal(4, await ConDbAsync(c => c.Productos.Where(p => p.ProductoId == id).Select(p => p.ExistenciaMinima).SingleAsync()));
    }

    [Fact]
    public async Task Ultimo_administrador_no_puede_desactivarse_ni_perder_su_rol()
    {
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var usuarios = sp.GetRequiredService<ServicioUsuarios>();
        Assert.False((await usuarios.CambiarEstadoAsync(Bd.AdministradorId, false, Bd.AdministradorId)).Exitoso);
        var edicion = sp.GetRequiredService<ServicioEdicionUsuarios>();
        var modelo = (await edicion.ObtenerAsync(Bd.AdministradorId))!;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        modelo.RolesSeleccionados = [await db.Roles.Where(r => r.Name == "Consulta").Select(r => r.Id).SingleAsync()];
        Assert.False((await edicion.ActualizarAsync(modelo, Bd.AdministradorId)).Exitoso);
        await using var consulta = Bd.Servicios.CreateAsyncScope();
        var manager = consulta.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var cuenta = (await manager.FindByIdAsync(Bd.AdministradorId))!;
        Assert.True(cuenta.Activo);
        Assert.True(await manager.IsInRoleAsync(cuenta, "Administrador"));
    }

    [Fact]
    public async Task Solo_se_eliminan_roles_sin_usuarios_y_distintos_de_administrador()
    {
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var servicio = new ServicioRoles(db, sp.GetRequiredService<RoleManager<ApplicationRole>>(),
            Versiones(sp), sp.GetRequiredService<OperacionInventario>());
        var nombre = "Temporal " + Guid.NewGuid().ToString("N");
        await servicio.GuardarAsync(new RolViewModel { Nombre = nombre }, Bd.Administrador);
        var id = await db.Roles.Where(r => r.Name == nombre).Select(r => r.Id).SingleAsync();
        var rol = (await servicio.ObtenerAsync(id))!;
        await servicio.EliminarAsync(new EliminarRolViewModel { Id = id, Version = rol.Version! }, Bd.Administrador);
        Assert.False(await db.Roles.AnyAsync(r => r.Id == id));
        foreach (var protegido in new[] { "Administrador", "Consulta" })
        {
            id = await db.Roles.Where(r => r.Name == protegido).Select(r => r.Id).SingleAsync();
            rol = (await servicio.ObtenerAsync(id))!;
            await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.EliminarAsync(
                new EliminarRolViewModel { Id = id, Version = rol.Version! }, Bd.Administrador));
            Assert.True(await db.Roles.AnyAsync(r => r.Id == id));
        }
    }
}
