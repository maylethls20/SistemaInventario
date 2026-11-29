using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Servicios;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class PruebasCorreoUsuarios(BaseDatosPruebas bd)
{
    private const string Clave = "Solo-Pruebas1!";

    private async Task<ApplicationUser> CrearAsync(string? correo)
    {
        await using var scope = bd.Servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var servicio = scope.ServiceProvider.GetRequiredService<ServicioUsuarios>();
        var rol = await db.Roles.Where(r => r.Name == "Consulta").Select(r => r.Id).SingleAsync();
        var nombre = "correo." + Guid.NewGuid().ToString("N");
        Assert.True((await servicio.CrearAsync("Prueba correo", nombre, Clave, true, [rol], bd.AdministradorId, correo)).Exitoso);
        return await db.Users.AsNoTracking().SingleAsync(u => u.UserName == nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Permite_varias_cuentas_sin_correo_y_conserva_su_contrasena(string? correo)
    {
        var cuenta = await CrearAsync(correo);
        var otra = await CrearAsync(correo);
        Assert.Null(cuenta.Email);
        Assert.Null(otra.NormalizedEmail);
        await using var scope = bd.Servicios.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().CheckPasswordAsync(cuenta, Clave));
    }

    [Fact]
    public async Task Guarda_correo_sin_espacios_y_lo_muestra_en_listado()
    {
        var correo = Guid.NewGuid().ToString("N") + "@example.invalid";
        var cuenta = await CrearAsync("  " + correo + "  ");
        Assert.Equal(correo, cuenta.Email);
        Assert.Equal(correo.ToUpperInvariant(), cuenta.NormalizedEmail);
        await using var scope = bd.Servicios.CreateAsyncScope();
        var listado = await scope.ServiceProvider.GetRequiredService<ServicioUsuarios>().ConsultarAsync();
        Assert.Equal(correo, listado.Single(u => u.Id == cuenta.Id).Correo);
    }

    [Fact]
    public async Task Crear_rechaza_duplicados_normalizados_formato_invalido_y_exceso_de_longitud()
    {
        var cuenta = await CrearAsync(Guid.NewGuid() + "@example.invalid");
        foreach (var correo in new[] { "  " + cuenta.Email!.ToUpperInvariant() + "  ", "sin-arroba", new string('a', 250) + "@example.invalid" })
        {
            await using var scope = bd.Servicios.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var rol = await db.Roles.Where(r => r.Name == "Consulta").Select(r => r.Id).SingleAsync();
            var nombre = "rechazo." + Guid.NewGuid().ToString("N");
            var resultado = await scope.ServiceProvider.GetRequiredService<ServicioUsuarios>()
                .CrearAsync("Rechazo", nombre, Clave, true, [rol], bd.AdministradorId, correo);
            Assert.False(resultado.Exitoso);
            Assert.False(await db.Users.AnyAsync(u => u.UserName == nombre));
        }
    }

    [Fact]
    public async Task Editar_y_quitar_correo_conserva_clave_y_registra_auditoria()
    {
        var cuenta = await CrearAsync(Guid.NewGuid() + "@example.invalid");
        foreach (var correo in new string?[] { Guid.NewGuid() + "@example.invalid", null })
        {
            await using var scope = bd.Servicios.CreateAsyncScope();
            var servicio = scope.ServiceProvider.GetRequiredService<ServicioEdicionUsuarios>();
            var modelo = (await servicio.ObtenerAsync(cuenta.Id))!;
            modelo.Correo = correo;
            Assert.True((await servicio.ActualizarAsync(modelo, bd.AdministradorId)).Exitoso);
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var actual = await db.Users.AsNoTracking().SingleAsync(u => u.Id == cuenta.Id);
            Assert.Equal(correo, actual.Email);
            Assert.Equal(cuenta.PasswordHash, actual.PasswordHash);
            Assert.NotEqual(cuenta.SecurityStamp, actual.SecurityStamp);
        }
        await using var verificacion = bd.Servicios.CreateAsyncScope();
        var registros = await verificacion.ServiceProvider.GetRequiredService<ApplicationDbContext>().RegistrosAuditoria
            .Where(a => a.RegistroAfectadoId == cuenta.Id && a.Accion == "EdicionUsuario").ToListAsync();
        Assert.Equal(2, registros.Count);
        Assert.All(registros, a => Assert.DoesNotContain(Clave, a.Descripcion));
    }

    [Fact]
    public async Task Editar_rechaza_correo_de_otra_cuenta_y_formato_invalido()
    {
        var cuenta = await CrearAsync(Guid.NewGuid() + "@example.invalid");
        var otra = await CrearAsync(Guid.NewGuid() + "@example.invalid");
        foreach (var correo in new[] { otra.Email!.ToUpperInvariant(), "invalido" })
        {
            await using var scope = bd.Servicios.CreateAsyncScope();
            var servicio = scope.ServiceProvider.GetRequiredService<ServicioEdicionUsuarios>();
            var modelo = (await servicio.ObtenerAsync(cuenta.Id))!;
            modelo.Correo = correo;
            Assert.False((await servicio.ActualizarAsync(modelo, bd.AdministradorId)).Exitoso);
            var actual = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.AsNoTracking().SingleAsync(u => u.Id == cuenta.Id);
            Assert.Equal(cuenta.Email, actual.Email);
            Assert.Equal(cuenta.PasswordHash, actual.PasswordHash);
        }
    }

    [Fact]
    public async Task Indice_SQL_impide_correo_duplicado_fuera_del_servicio()
    {
        var cuenta = await CrearAsync(Guid.NewGuid() + "@example.invalid");
        await using var scope = bd.Servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Users.Add(new ApplicationUser
        {
            Nombre = "Duplicado", UserName = Guid.NewGuid().ToString("N"),
            Email = cuenta.Email, NormalizedEmail = cuenta.NormalizedEmail
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Falla_de_auditoria_no_deja_el_correo_modificado()
    {
        var cuenta = await CrearAsync(Guid.NewGuid() + "@example.invalid");
        await using (var scope = bd.Servicios.CreateAsyncScope())
        {
            var servicio = scope.ServiceProvider.GetRequiredService<ServicioEdicionUsuarios>();
            var modelo = (await servicio.ObtenerAsync(cuenta.Id))!;
            modelo.Correo = Guid.NewGuid() + "@example.invalid";
            bd.Interruptor.Fallar = true;
            try { await Assert.ThrowsAnyAsync<Exception>(() => servicio.ActualizarAsync(modelo, bd.AdministradorId)); }
            finally { bd.Interruptor.Fallar = false; }
        }
        await using var lectura = bd.Servicios.CreateAsyncScope();
        var actual = await lectura.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.AsNoTracking().SingleAsync(u => u.Id == cuenta.Id);
        Assert.Equal(cuenta.Email, actual.Email);
        Assert.Equal(cuenta.SecurityStamp, actual.SecurityStamp);
    }
}
