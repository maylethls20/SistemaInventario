namespace SistemaInventario.Configuracion;

public sealed class RecuperacionCuentaOptions
{
    public const string Seccion = "RecuperacionCuenta";
    public bool Habilitada { get; set; }
    public string UrlPublica { get; set; } = "";
    public string ServidorSmtp { get; set; } = "";
    public int PuertoSmtp { get; set; } = 587;
    public string Remitente { get; set; } = "";
    public string UsuarioSmtp { get; set; } = "";
    public string ClaveSmtp { get; set; } = "";

    public bool EsValida() => !Habilitada ||
        (Uri.TryCreate(UrlPublica, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo)
        && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment)
        && !string.IsNullOrWhiteSpace(ServidorSmtp) && PuertoSmtp is > 0 and <= 65535
        && !string.IsNullOrWhiteSpace(Remitente)
        && Seguridad.CorreoUsuario.EsValido(Remitente)
        && !string.IsNullOrWhiteSpace(UsuarioSmtp) && !string.IsNullOrWhiteSpace(ClaveSmtp));
}
