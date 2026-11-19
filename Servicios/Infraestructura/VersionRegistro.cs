using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
namespace SistemaInventario.Servicios.Infraestructura;
// Firma los campos editables sin cambiar el esquema de la base existente.
public sealed class VersionRegistro(IDataProtectionProvider provider)
{
    private readonly IDataProtector protector = provider.CreateProtector("Inventario.VersionRegistro.v1");
    private static string Huella(object datos) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(datos)));
    public string Crear(string entidad, object id, object datos) => protector.Protect($"{entidad}|{id}|{Huella(datos)}");
    public void Verificar(string? version, string entidad, object id, object datos)
    {
        try
        {
            if (!string.IsNullOrEmpty(version) && protector.Unprotect(version) == $"{entidad}|{id}|{Huella(datos)}") return;
        }
        catch (CryptographicException) { }
        throw new ReglaNegocioException("El registro cambió o el formulario venció. Vuelva al listado y abra nuevamente la edición.");
    }
}
