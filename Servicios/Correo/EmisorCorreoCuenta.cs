using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using SistemaInventario.Configuracion;

namespace SistemaInventario.Servicios.Correo;

public interface IEmisorCorreoCuenta
{
    Task EnviarAsync(string destinatario, string asunto, string texto);
}

public sealed class EmisorCorreoCuenta(IOptions<RecuperacionCuentaOptions> opciones) : IEmisorCorreoCuenta
{
    public async Task EnviarAsync(string destinatario, string asunto, string texto)
    {
        var o = opciones.Value;
        if (!o.Habilitada || !o.EsValida())
            throw new InvalidOperationException("El envío de recuperación no está configurado.");
        using var mensaje = new MailMessage(o.Remitente, destinatario, asunto, texto);
        using var smtp = new SmtpClient(o.ServidorSmtp, o.PuertoSmtp)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(o.UsuarioSmtp, o.ClaveSmtp),
            Timeout = 15000
        };
        await smtp.SendMailAsync(mensaje);
    }
}
