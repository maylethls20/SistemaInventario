using System.Collections.Concurrent;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SistemaInventario.Configuracion;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Correo;

namespace SistemaInventario.Pruebas;

// Nunca conecta a SMTP ni entrega mensajes a destinatarios reales.
public sealed class EmisorCorreoPruebas : IEmisorCorreoCuenta
{
    public ConcurrentQueue<(string Destinatario, string Texto)> Mensajes { get; } = new();
    public Task EnviarAsync(string destinatario, string asunto, string texto)
    {
        Mensajes.Enqueue((destinatario, texto));
        return Task.CompletedTask;
    }
}

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class PruebasRecuperacionCuenta(BaseDatosPruebas bd)
{
    private const string ClaveInicial = "Solo-Pruebas1!";
    private const string ClaveNueva = "Solo-Pruebas2!";
    private async Task<ApplicationUser> CrearAsync(bool confirmado = false, bool activo = true, bool conRol = true)
    {
        await using var scope = bd.Servicios.CreateAsyncScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var cuenta = new ApplicationUser
        {
            UserName = "rec." + Guid.NewGuid().ToString("N"), Nombre = "Recuperación",
            Email = Guid.NewGuid().ToString("N") + "@example.invalid", EmailConfirmed = confirmado, Activo = activo
        };
        Assert.True((await usuarios.CreateAsync(cuenta, ClaveInicial)).Succeeded);
        if (conRol) Assert.True((await usuarios.AddToRoleAsync(cuenta, "Consulta")).Succeeded);
        return cuenta;
    }
    private async Task<T> ConServicio<T>(Func<ServicioRecuperacionCuenta, Task<T>> accion)
    {
        await using var scope = bd.Servicios.CreateAsyncScope();
        return await accion(scope.ServiceProvider.GetRequiredService<ServicioRecuperacionCuenta>());
    }
    private async Task<string> SolicitarAsync(ApplicationUser cuenta, bool confirmar)
    {
        await ConServicio(async s => { await s.SolicitarAsync(cuenta.Email, confirmar); return true; });
        var mensaje = bd.Servicios.GetRequiredService<EmisorCorreoPruebas>().Mensajes.Last(m => m.Destinatario == cuenta.Email);
        var enlace = mensaje.Texto.Split('\n').Single(l => l.StartsWith("https://", StringComparison.Ordinal));
        Assert.StartsWith("https://inventario.example.invalid/Recuperacion/", enlace);
        return QueryHelpers.ParseQuery(new Uri(enlace).Query)["Codigo"].ToString();
    }
    private async Task<ApplicationUser> LeerAsync(string id)
    {
        await using var scope = bd.Servicios.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.AsNoTracking().SingleAsync(u => u.Id == id);
    }

    [Fact]
    public async Task Confirmar_y_restablecer_cambia_clave_invalida_sesion_y_no_permite_reutilizar_enlaces()
    {
        var cuenta = await CrearAsync();
        var confirmacion = await SolicitarAsync(cuenta, true);
        Assert.True((await ConServicio(s => s.AplicarAsync(cuenta.Id, confirmacion, null, true))).Succeeded);
        Assert.False((await ConServicio(s => s.AplicarAsync(cuenta.Id, confirmacion, null, true))).Succeeded);
        cuenta = await LeerAsync(cuenta.Id);
        Assert.True(cuenta.EmailConfirmed);
        var anterior = cuenta.SecurityStamp;
        var codigo = await SolicitarAsync(cuenta, false);
        Assert.True((await ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, ClaveNueva, false))).Succeeded);
        Assert.False((await ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, ClaveInicial, false))).Succeeded);
        var actual = await LeerAsync(cuenta.Id);
        Assert.True(anterior != actual.SecurityStamp);
        await using var scope = bd.Servicios.CreateAsyncScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True(await usuarios.CheckPasswordAsync(actual, ClaveNueva));
        Assert.False(await usuarios.CheckPasswordAsync(actual, ClaveInicial));
        var registros = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().RegistrosAuditoria
            .Where(a => a.RegistroAfectadoId == cuenta.Id).ToListAsync();
        Assert.Single(registros, a => a.Accion == "RestablecimientoContrasena");
        Assert.All(registros, a => Assert.False(a.Descripcion.Contains(codigo) || a.Descripcion.Contains(ClaveNueva) || a.Descripcion.Contains(actual.PasswordHash!)));
    }

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public async Task No_envia_recuperacion_sin_confirmacion_actividad_o_roles(bool confirmado, bool activo, bool rol)
    {
        var cuenta = await CrearAsync(confirmado, activo, rol);
        await ConServicio(async s => { await s.SolicitarAsync(cuenta.Email, false); return true; });
        Assert.DoesNotContain(bd.Servicios.GetRequiredService<EmisorCorreoPruebas>().Mensajes, m => m.Destinatario == cuenta.Email);
    }

    [Fact]
    public async Task Correo_inexistente_no_envia_mensaje()
    {
        var correo = Guid.NewGuid() + "@example.invalid";
        await ConServicio(async s => { await s.SolicitarAsync(correo, false); return true; });
        Assert.DoesNotContain(bd.Servicios.GetRequiredService<EmisorCorreoPruebas>().Mensajes, m => m.Destinatario == correo);
    }

    [Fact]
    public async Task Cambio_de_correo_retira_confirmacion_e_invalida_enlace_anterior()
    {
        var cuenta = await CrearAsync(true);
        var token = await SolicitarAsync(cuenta, false);
        await using var scope = bd.Servicios.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<ServicioEdicionUsuarios>();
        var modelo = await servicio.ObtenerAsync(cuenta.Id);
        Assert.NotNull(modelo);
        modelo.Correo = Guid.NewGuid() + "@example.invalid";
        Assert.True((await servicio.ActualizarAsync(modelo, bd.AdministradorId)).Exitoso);
        Assert.False((await LeerAsync(cuenta.Id)).EmailConfirmed);
        Assert.False((await ConServicio(s => s.AplicarAsync(cuenta.Id, token, ClaveNueva, false))).Succeeded);
    }

    [Theory]
    [InlineData("alterado")]
    [InlineData("otro-usuario")]
    [InlineData("vencido")]
    [InlineData("inactivo")]
    public async Task Rechaza_enlaces_invalidos_sin_cambiar_clave(string caso)
    {
        var cuenta = await CrearAsync(true);
        var codigo = await SolicitarAsync(cuenta, false);
        var opciones = bd.Servicios.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;
        var plazo = opciones.TokenLifespan;
        var id = cuenta.Id;
        if (caso == "alterado") codigo = "%%%";
        if (caso == "otro-usuario") id = (await CrearAsync(true)).Id;
        if (caso == "inactivo")
        {
            await using var scope = bd.Servicios.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.Where(u => u.Id == cuenta.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Activo, false));
        }
        try
        {
            if (caso == "vencido") opciones.TokenLifespan = TimeSpan.FromSeconds(-1);
            Assert.False((await ConServicio(s => s.AplicarAsync(id, codigo, ClaveNueva, false))).Succeeded);
            Assert.True((await LeerAsync(cuenta.Id)).PasswordHash == cuenta.PasswordHash);
        }
        finally { opciones.TokenLifespan = plazo; }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Falla_de_auditoria_revierte_confirmacion_o_clave(bool confirmar)
    {
        var cuenta = await CrearAsync(!confirmar);
        var codigo = await SolicitarAsync(cuenta, confirmar);
        bd.Interruptor.Fallar = true;
        try { await Assert.ThrowsAnyAsync<Exception>(() => ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, ClaveNueva, confirmar))); }
        finally { bd.Interruptor.Fallar = false; }
        var actual = await LeerAsync(cuenta.Id);
        Assert.Equal(cuenta.EmailConfirmed, actual.EmailConfirmed);
        Assert.True(cuenta.PasswordHash == actual.PasswordHash);
        Assert.True(cuenta.SecurityStamp == actual.SecurityStamp);
    }

    [Fact]
    public async Task Dos_consumos_simultaneos_cambian_clave_solo_una_vez()
    {
        var cuenta = await CrearAsync(true);
        var codigo = await SolicitarAsync(cuenta, false);
        var resultados = await Task.WhenAll(
            ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, ClaveNueva, false)),
            ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, ClaveNueva, false)));
        Assert.Single(resultados, r => r.Succeeded);
    }

    [Fact]
    public async Task Deshabilitada_no_envia_ni_aplica_enlaces()
    {
        var cuenta = await CrearAsync(true);
        var codigo = await SolicitarAsync(cuenta, false);
        var opciones = bd.Servicios.GetRequiredService<IOptions<RecuperacionCuentaOptions>>().Value;
        var emisor = bd.Servicios.GetRequiredService<EmisorCorreoPruebas>();
        var antes = emisor.Mensajes.Count;
        opciones.Habilitada = false;
        try
        {
            await ConServicio(async s => { await s.SolicitarAsync(cuenta.Email, false); return true; });
            Assert.Equal(antes, emisor.Mensajes.Count);
            Assert.False((await ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, ClaveNueva, false))).Succeeded);
        }
        finally { opciones.Habilitada = true; }
    }

    [Fact]
    public async Task Correo_opcional_rechaza_duplicado_normalizado_y_formato_invalido()
    {
        var cuenta = await CrearAsync();
        await using var scope = bd.Servicios.CreateAsyncScope();
        var servicio = scope.ServiceProvider.GetRequiredService<ServicioUsuarios>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var rol = await db.Roles.Where(r => r.Name == "Consulta").Select(r => r.Id).SingleAsync();
        foreach (var correo in new[] { "  " + cuenta.Email!.ToUpperInvariant() + "  ", "sin-arroba" })
            Assert.False((await servicio.CrearAsync("Prueba", "u." + Guid.NewGuid().ToString("N"), ClaveInicial, true, [rol], bd.AdministradorId, correo)).Exitoso);
        Assert.True((await servicio.CrearAsync("Sin correo", "u." + Guid.NewGuid().ToString("N"), ClaveInicial, true, [rol], bd.AdministradorId)).Exitoso);
    }

    [Fact]
    public async Task Clave_debil_no_consume_enlace_y_bloqueo_se_limpia_al_restablecer()
    {
        var cuenta = await CrearAsync(true);
        var codigo = await SolicitarAsync(cuenta, false);
        Assert.False((await ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, "debil", false))).Succeeded);
        await using (var scope = bd.Servicios.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Users.Where(u => u.Id == cuenta.Id).ExecuteUpdateAsync(s => s
                .SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddHours(1))
                .SetProperty(u => u.AccessFailedCount, 5));
        }
        Assert.True((await ConServicio(s => s.AplicarAsync(cuenta.Id, codigo, ClaveNueva, false))).Succeeded);
        var actual = await LeerAsync(cuenta.Id);
        Assert.Null(actual.LockoutEnd);
        Assert.Equal(0, actual.AccessFailedCount);
    }

    [Fact]
    public async Task Indice_SQL_impide_correo_duplicado_incluso_fuera_del_servicio()
    {
        var cuenta = await CrearAsync();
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
    public void Configuracion_exige_HTTPS_y_SMTP_completo_solo_cuando_se_habilita()
    {
        var opciones = new RecuperacionCuentaOptions();
        Assert.True(opciones.EsValida());
        opciones.Habilitada = true;
        Assert.False(opciones.EsValida());
        opciones.UrlPublica = "https://inventario.example.invalid";
        opciones.ServidorSmtp = "smtp.example.invalid";
        opciones.Remitente = "inventario@example.invalid";
        opciones.UsuarioSmtp = "cuenta-pruebas";
        opciones.ClaveSmtp = "solo-configuracion-ficticia";
        Assert.True(opciones.EsValida());
        opciones.UrlPublica = "http://inventario.example.invalid";
        Assert.False(opciones.EsValida());
        opciones.UrlPublica = "https://inventario.example.invalid/?destino=otro";
        Assert.False(opciones.EsValida());
    }
}
