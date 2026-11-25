using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaInventario.Configuracion;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Correo;

namespace SistemaInventario.Servicios;

public sealed class ServicioRecuperacionCuenta(
    ApplicationDbContext db, UserManager<ApplicationUser> usuarios,
    IEmisorCorreoCuenta emisor, IOptions<RecuperacionCuentaOptions> opciones,
    ILogger<ServicioRecuperacionCuenta> logger)
{
    public bool Habilitada => opciones.Value.Habilitada;
    public const string RespuestaSolicitud = "Si la cuenta cumple las condiciones, recibirá un enlace en su correo. Revise también la carpeta de correo no deseado.";
    private static IdentityResult EnlaceInvalido() => IdentityResult.Failed(new IdentityError
    {
        Code = "EnlaceInvalido", Description = "El enlace no es válido o ya venció. Solicite uno nuevo."
    });

    public async Task SolicitarAsync(string? correo, bool confirmarCorreo)
    {
        if (!Habilitada) return;
        correo = CorreoUsuario.Normalizar(correo);
        if (correo is null || !CorreoUsuario.EsValido(correo)) return;
        var cuenta = await usuarios.FindByEmailAsync(correo);
        if (cuenta is null || !cuenta.Activo || (await usuarios.GetRolesAsync(cuenta)).Count == 0) return;
        if (confirmarCorreo ? cuenta.EmailConfirmed : !cuenta.EmailConfirmed) return;
        var token = confirmarCorreo
            ? await usuarios.GenerateEmailConfirmationTokenAsync(cuenta)
            : await usuarios.GeneratePasswordResetTokenAsync(cuenta);
        var ruta = confirmarCorreo ? "ConfirmarCorreo" : "Restablecer";
        // El origen proviene de configuración validada, nunca del encabezado Host de la solicitud.
        var enlace = QueryHelpers.AddQueryString(opciones.Value.UrlPublica.TrimEnd('/') + "/Recuperacion/" + ruta,
            new Dictionary<string, string?>
            {
                ["UsuarioId"] = cuenta.Id,
                ["Codigo"] = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token))
            });
        try
        {
            await emisor.EnviarAsync(cuenta.Email!, confirmarCorreo ? "Confirme su correo electrónico" : "Restablezca su contraseña",
                $"Abra este enlace para {(confirmarCorreo ? "confirmar su correo" : "elegir una nueva contraseña")}:\n{enlace}\n\n" +
                "El enlace vence en una hora. Si no solicitó esta operación, ignore este mensaje.");
        }
        catch (Exception)
        {
            // El proveedor puede incluir datos del mensaje en la excepción: no registrar tokens ni destinatarios.
            logger.LogWarning("No fue posible enviar un enlace de cuenta. Revise la configuración del servicio de correo.");
        }
    }

    public async Task<IdentityResult> AplicarAsync(string usuarioId, string codigo, string? nuevaContrasena, bool confirmarCorreo)
    {
        if (!Habilitada || string.IsNullOrWhiteSpace(usuarioId) || usuarioId.Length > 450 ||
            string.IsNullOrWhiteSpace(codigo) || codigo.Length > 4096) return EnlaceInvalido();
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(codigo)); }
        catch (FormatException) { return EnlaceInvalido(); }

        await using var tx = await db.Database.BeginTransactionAsync();
        // Dos consumos del mismo enlace se serializan; el primero cambia SecurityStamp.
        var cuenta = await db.Users.FromSql($"SELECT * FROM [dbo].[AspNetUsers] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {usuarioId}")
            .SingleOrDefaultAsync();
        if (cuenta is null) return EnlaceInvalido();
        await db.Entry(cuenta).ReloadAsync();
        if (!cuenta.Activo || string.IsNullOrEmpty(cuenta.Email) || (await usuarios.GetRolesAsync(cuenta)).Count == 0)
            return EnlaceInvalido();
        if (confirmarCorreo ? cuenta.EmailConfirmed : !cuenta.EmailConfirmed) return EnlaceInvalido();

        var resultado = confirmarCorreo
            ? await usuarios.ConfirmEmailAsync(cuenta, token)
            : await usuarios.ResetPasswordAsync(cuenta, token, nuevaContrasena ?? "");
        if (!resultado.Succeeded)
        {
            db.ChangeTracker.Clear();
            return resultado.Errors.Any(e => e.Code == "InvalidToken") ? EnlaceInvalido() : resultado;
        }
        // Invalida enlaces anteriores y sesiones desde su siguiente solicitud.
        var seguridad = await usuarios.UpdateSecurityStampAsync(cuenta);
        if (!seguridad.Succeeded) { db.ChangeTracker.Clear(); return EnlaceInvalido(); }
        if (!confirmarCorreo)
        {
            var desbloqueo = await usuarios.SetLockoutEndDateAsync(cuenta, null);
            var intentos = await usuarios.ResetAccessFailedCountAsync(cuenta);
            if (!desbloqueo.Succeeded || !intentos.Succeeded) { db.ChangeTracker.Clear(); return EnlaceInvalido(); }
        }
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            UsuarioId = cuenta.Id, FechaHora = DateTime.UtcNow,
            Accion = confirmarCorreo ? "ConfirmacionCorreo" : "RestablecimientoContrasena",
            EntidadAfectada = "Usuario", RegistroAfectadoId = cuenta.Id,
            Descripcion = confirmarCorreo ? "La persona confirmó su correo electrónico." : "La persona restableció su contraseña mediante un enlace temporal."
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return IdentityResult.Success;
    }
}
