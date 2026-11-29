using System.ComponentModel.DataAnnotations;

namespace SistemaInventario.Seguridad;

public static class CorreoUsuario
{
    public static string? Normalizar(string? correo) => string.IsNullOrWhiteSpace(correo) ? null : correo.Trim();
    public static bool EsValido(string? correo) => correo is null ||
        (correo.Length <= 256 && new EmailAddressAttribute().IsValid(correo));
}
