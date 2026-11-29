using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StbImageNext;
using StbImageNext.Encoders;
using SistemaInventario.Data;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Productos;

namespace SistemaInventario.Pruebas;

[Collection(ColeccionBaseDatos.Nombre)]
public sealed class PruebasImagenesProductos(BaseDatosPruebas bd) : PruebasMovimientosBase(bd)
{
    private static ServicioProductos Servicio(IServiceProvider sp) => new(
        sp.GetRequiredService<ApplicationDbContext>(),
        new VersionRegistro(sp.GetRequiredService<IDataProtectionProvider>()),
        sp.GetRequiredService<OperacionInventario>());

    private static byte[] Imagen(bool jpeg = false, int ancho = 8)
    {
        var pixeles = Enumerable.Repeat((byte)120, ancho * 8 * 4).ToArray();
        return jpeg ? JpgEncoder.EncodeToByteArray(pixeles, ancho, 8, ColorComponents.RedGreenBlueAlpha, 85)
            : PngEncoder.EncodeToByteArray(pixeles, ancho, 8, ColorComponents.RedGreenBlueAlpha);
    }

    private static IFormFile Archivo(byte[] bytes) => new FormFile(new MemoryStream(bytes), 0, bytes.Length,
        "ArchivoImagen", "../../archivo.png") { Headers = new HeaderDictionary(), ContentType = "text/plain" };

    private async Task<int> CrearAsync(IFormFile? archivo = null)
    {
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var m = new ProductoViewModel { Codigo = Guid.NewGuid().ToString("N")[..20], Nombre = "Producto con foto",
            CategoriaId = Bd.CategoriaId, MarcaId = Bd.MarcaId, CostoReferencia = 10, PrecioVenta = 15, ArchivoImagen = archivo };
        await Servicio(scope.ServiceProvider).GuardarAsync(m, Bd.Administrador);
        return await db.Productos.Where(p => p.Codigo == m.Codigo).Select(p => p.ProductoId).SingleAsync();
    }

    private async Task ActualizarAsync(int id, Action<ProductoViewModel> cambiar)
    {
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var s = Servicio(scope.ServiceProvider);
        var m = (await s.ObtenerAsync(id))!;
        cambiar(m);
        await s.GuardarAsync(m, Bd.Administrador);
    }

    [Fact]
    public async Task Foto_opcional_se_carga_reemplaza_conserva_y_quita_sin_cambiar_existencias()
    {
        var sinFoto = await CrearAsync();
        Assert.Null(await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == sinFoto).Select(p => p.ImagenVersion).SingleAsync()));
        var id = await CrearAsync(Archivo(Imagen()));
        await InventarioInicialAsync((id, 7));
        var version = await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == id).Select(p => p.ImagenVersion).SingleAsync());
        var original = await ConDbAsync(db => db.ImagenesProductos.SingleAsync(i => i.ProductoId == id));
        Assert.NotNull(version);
        Assert.Equal("image/png", original.TipoContenido);
        await ActualizarAsync(id, m => m.Nombre = "Nombre actualizado");
        Assert.Equal(original.Contenido, await ConDbAsync(db => db.ImagenesProductos.Where(i => i.ProductoId == id).Select(i => i.Contenido).SingleAsync()));
        Assert.Equal(version, await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == id).Select(p => p.ImagenVersion).SingleAsync()));
        await ActualizarAsync(id, m => m.ArchivoImagen = Archivo(Imagen(jpeg: true)));
        Assert.Equal("image/jpeg", await ConDbAsync(db => db.ImagenesProductos.Where(i => i.ProductoId == id).Select(i => i.TipoContenido).SingleAsync()));
        Assert.NotEqual(version, await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == id).Select(p => p.ImagenVersion).SingleAsync()));
        await ActualizarAsync(id, m => m.QuitarImagen = true);
        Assert.False(await ConDbAsync(db => db.ImagenesProductos.AnyAsync(i => i.ProductoId == id)));
        Assert.Null(await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == id).Select(p => p.ImagenVersion).SingleAsync()));
        await AfirmarExistenciaAsync(id, 7);
    }

    [Theory]
    [InlineData("vacio")]
    [InlineData("html")]
    [InlineData("svg")]
    [InlineData("danado")]
    [InlineData("grande")]
    [InlineData("dimensiones")]
    public async Task Archivo_invalido_no_cambia_el_producto_ni_su_imagen(string caso)
    {
        var id = await CrearAsync(Archivo(Imagen()));
        var bytes = caso switch
        {
            "vacio" => Array.Empty<byte>(),
            "html" => System.Text.Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>"),
            "svg" => System.Text.Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'></svg>"),
            "danado" => Imagen()[..25],
            "grande" => new byte[ImagenesProducto.MaximoBytes + 1],
            _ => Imagen(ancho: 5000)
        };
        var antes = await ConDbAsync(db => db.Productos.AsNoTracking().SingleAsync(p => p.ProductoId == id));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => ActualizarAsync(id, m =>
        { m.Nombre = "No guardar"; m.ArchivoImagen = Archivo(bytes); }));
        var despues = await ConDbAsync(db => db.Productos.AsNoTracking().SingleAsync(p => p.ProductoId == id));
        Assert.Equal(antes.Nombre, despues.Nombre);
        Assert.Equal(antes.ImagenVersion, despues.ImagenVersion);
    }

    [Fact]
    public async Task Falla_de_auditoria_revierte_la_foto_y_los_datos_del_producto()
    {
        var id = await CrearAsync(Archivo(Imagen()));
        var antes = await ConDbAsync(db => db.ImagenesProductos.SingleAsync(i => i.ProductoId == id));
        var version = await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == id).Select(p => p.ImagenVersion).SingleAsync());
        Bd.Interruptor.Fallar = true;
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => ActualizarAsync(id, m =>
            { m.Nombre = "No guardar"; m.ArchivoImagen = Archivo(Imagen(jpeg: true)); }));
        }
        finally { Bd.Interruptor.Fallar = false; }
        Assert.Equal(antes.Contenido, await ConDbAsync(db => db.ImagenesProductos.Where(i => i.ProductoId == id).Select(i => i.Contenido).SingleAsync()));
        Assert.Equal(version, await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == id).Select(p => p.ImagenVersion).SingleAsync()));
        Assert.Equal("Producto con foto", await ConDbAsync(db => db.Productos.Where(p => p.ProductoId == id).Select(p => p.Nombre).SingleAsync()));
    }

    [Fact]
    public async Task Foto_nueva_invalida_el_formulario_anterior()
    {
        var id = await CrearAsync();
        ProductoViewModel viejo;
        await using (var scope = Bd.Servicios.CreateAsyncScope()) viejo = (await Servicio(scope.ServiceProvider).ObtenerAsync(id))!;
        await ActualizarAsync(id, m => m.ArchivoImagen = Archivo(Imagen()));
        await using var guardar = Bd.Servicios.CreateAsyncScope();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio(guardar.ServiceProvider).GuardarAsync(viejo, Bd.Administrador));
        Assert.True(await ConDbAsync(db => db.ImagenesProductos.AnyAsync(i => i.ProductoId == id)));
    }

    [Fact]
    public async Task Consulta_no_puede_cargar_fotos_y_no_se_puede_quitar_y_cargar_a_la_vez()
    {
        var id = await CrearAsync();
        await using var scope = Bd.Servicios.CreateAsyncScope();
        var s = Servicio(scope.ServiceProvider);
        var m = (await s.ObtenerAsync(id))!;
        m.ArchivoImagen = Archivo(Imagen());
        await Assert.ThrowsAsync<ReglaNegocioException>(() => s.GuardarAsync(m, Bd.Consulta));
        m.QuitarImagen = true;
        await Assert.ThrowsAsync<ReglaNegocioException>(() => s.GuardarAsync(m, Bd.Administrador));
        Assert.False(await ConDbAsync(db => db.ImagenesProductos.AnyAsync(i => i.ProductoId == id)));
    }

    [Fact]
    public async Task Imagen_valida_conserva_sus_dimensiones_al_procesarla()
    {
        var resultado = await ImagenesProducto.PrepararAsync(Archivo(Imagen(ancho: 2400)));
        var imagen = ImageResult.FromMemory(resultado.Contenido);
        Assert.Equal(2400, imagen.Width);
        Assert.Equal(8, imagen.Height);
    }
}
