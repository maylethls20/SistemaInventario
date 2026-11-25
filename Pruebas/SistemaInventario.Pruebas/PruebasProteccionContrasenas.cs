using System.Buffers.Binary;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Servicios;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class PruebasProteccionContrasenas(BaseDatosPruebas bd)
{
    [Fact]
    public async Task Creacion_real_usa_hash_con_sal_independiente_y_no_lo_incluye_en_auditoria()
    {
        await using var scope = bd.Servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var servicio = new ServicioUsuarios(db, usuarios);
        // Credencial aleatoria y exclusiva de esta prueba. No se imprime ni se registra.
        var clave = "Aa1!" + Guid.NewGuid().ToString("N");
        var rol = await db.Roles.Where(r => r.Name == "Consulta").Select(r => r.Id).SingleAsync();
        var cuentas = new List<ApplicationUser>();
        for (var i = 0; i < 2; i++)
        {
            var nombre = "hash." + Guid.NewGuid().ToString("N");
            var resultado = await servicio.CrearAsync("Prueba de protección", nombre, clave, true, [rol], bd.AdministradorId);
            Assert.True(resultado.Exitoso);
            db.ChangeTracker.Clear();
            var cuenta = await usuarios.FindByNameAsync(nombre);
            Assert.NotNull(cuenta);
            Assert.NotNull(cuenta.PasswordHash);
            Assert.True(cuenta.PasswordHash != clave);
            Assert.True(await usuarios.CheckPasswordAsync(cuenta, clave));
            Assert.False(await usuarios.CheckPasswordAsync(cuenta, clave + "incorrecta"));
            cuentas.Add(cuenta);

            var auditoria = await db.RegistrosAuditoria.Where(a => a.RegistroAfectadoId == cuenta.Id).ToListAsync();
            Assert.NotEmpty(auditoria);
            Assert.All(auditoria, a =>
            {
                Assert.False(a.Descripcion.Contains(clave, StringComparison.Ordinal));
                Assert.False(a.Descripcion.Contains(cuenta.PasswordHash, StringComparison.Ordinal));
            });
        }
        var sal1 = LeerSal(cuentas[0].PasswordHash!);
        var sal2 = LeerSal(cuentas[1].PasswordHash!);
        Assert.False(sal1.SequenceEqual(sal2));
        Assert.True(cuentas[0].PasswordHash != cuentas[1].PasswordHash);
    }

    private static byte[] LeerSal(string hash)
    {
        // Formato Identity V3: marcador, PRF, iteraciones, longitud de sal, sal y subclave.
        var datos = Convert.FromBase64String(hash);
        Assert.Equal(1, datos[0]);
        Assert.Equal(2u, BinaryPrimitives.ReadUInt32BigEndian(datos.AsSpan(1, 4))); // HMAC-SHA512
        Assert.True(BinaryPrimitives.ReadUInt32BigEndian(datos.AsSpan(5, 4)) >= 100_000);
        var longitud = checked((int)BinaryPrimitives.ReadUInt32BigEndian(datos.AsSpan(9, 4)));
        Assert.True(longitud >= 16);
        Assert.True(datos.Length >= 13 + longitud + 32);
        return datos.AsSpan(13, longitud).ToArray();
    }

    [Fact]
    public async Task Identity_rechaza_clave_debil_con_mensaje_en_espanol()
    {
        await using var scope = bd.Servicios.CreateAsyncScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var cuenta = new ApplicationUser { UserName = "debil." + Guid.NewGuid().ToString("N"), Nombre = "Prueba" };
        var resultado = await usuarios.CreateAsync(cuenta, "abcdefgh");
        Assert.False(resultado.Succeeded);
        Assert.Contains(resultado.Errors, e => e.Code == "PasswordRequiresDigit" && e.Description == "La contraseña debe incluir al menos un número.");
        Assert.Contains(resultado.Errors, e => e.Code == "PasswordRequiresUpper" && e.Description == "La contraseña debe incluir al menos una letra mayúscula.");
        Assert.Null(await usuarios.FindByNameAsync(cuenta.UserName));
    }
}
