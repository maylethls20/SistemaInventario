using StbImageNext;
using StbImageNext.Encoders;

namespace SistemaInventario.Servicios.Infraestructura;

public static class ImagenesProducto
{
    public const int MaximoBytes = 2 * 1024 * 1024;

    public static async Task<(byte[] Contenido, string Tipo)> PrepararAsync(IFormFile archivo)
    {
        if (archivo.Length is <= 0 or > MaximoBytes)
            throw new ReglaNegocioException("Seleccione una imagen JPG o PNG de hasta 2 MB.");

        // No se usan rutas, nombres ni tipos de contenido enviados por el navegador.
        using var entrada = new MemoryStream();
        await using var origen = archivo.OpenReadStream();
        var buffer = new byte[8192];
        int leidos;
        while ((leidos = await origen.ReadAsync(buffer)) > 0)
        {
            if (entrada.Length + leidos > MaximoBytes)
                throw new ReglaNegocioException("La imagen supera el máximo de 2 MB.");
            await entrada.WriteAsync(buffer.AsMemory(0, leidos));
        }
        entrada.Position = 0;
        try
        {
            var bytes = entrada.ToArray();
            var png = bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var jpeg = bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 });
            if (!png && !jpeg)
                throw new ReglaNegocioException("Solo se permiten imágenes JPG o PNG.");
            var info = ImageInfo.FromStream(entrada);
            if (info.Width is <= 0 or > 4096 || info.Height is <= 0 or > 4096)
                throw new ReglaNegocioException("La imagen debe medir como máximo 4096 × 4096 píxeles.");
            var imagen = ImageResult.FromMemory(bytes, ColorComponents.RedGreenBlueAlpha);
            // Codificar solo los píxeles descarta nombres, metadatos y contenido añadido al archivo.
            var salida = jpeg
                ? JpgEncoder.EncodeToByteArray(imagen.Data, imagen.Width, imagen.Height, imagen.Comp, 85)
                : PngEncoder.EncodeToByteArray(imagen.Data, imagen.Width, imagen.Height, imagen.Comp);
            if (salida.Length > MaximoBytes)
                throw new ReglaNegocioException("La imagen procesada supera 2 MB. Seleccione una imagen más pequeña.");
            return (salida, jpeg ? "image/jpeg" : "image/png");
        }
        catch (Exception e) when (e is not ReglaNegocioException and not OutOfMemoryException and not OperationCanceledException)
        {
            throw new ReglaNegocioException("No se pudo leer la imagen. Seleccione un archivo JPG o PNG válido.");
        }
    }
}
