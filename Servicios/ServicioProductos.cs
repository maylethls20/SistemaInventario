using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Catalogos;
using SistemaInventario.ViewModels.Productos;
namespace SistemaInventario.Servicios;

public sealed class ServicioProductos(ApplicationDbContext db, VersionRegistro versiones, OperacionInventario operacion)
{
    // La existencia actual no pertenece a la edición del producto: solo la cambiarán movimientos.
    private static object Datos(Producto p) => new
    { p.Codigo, p.Nombre, p.Descripcion, p.CategoriaId, p.MarcaId, p.CostoReferencia, p.PrecioVenta, p.Activo, p.ExistenciaMinima, p.ImagenVersion };
    private string Version(Producto p) => versiones.Crear("Producto", p.ProductoId, Datos(p));
    private FilaProducto Fila(Producto p) => new()
    {
        Id = p.ProductoId, ImagenVersion = p.ImagenVersion, Codigo = p.Codigo, Nombre = p.Nombre, Categoria = p.Categoria.Nombre,
        Marca = p.Marca.Nombre, CostoReferencia = p.CostoReferencia, PrecioVenta = p.PrecioVenta,
        ExistenciaActual = p.ExistenciaActual, ExistenciaMinima = p.ExistenciaMinima, Activo = p.Activo, Version = Version(p)
    };
    public async Task<ResultadoProductos> ConsultarAsync(FiltroProductosViewModel f)
    {
        OperacionInventario.Validar(f);
        var q = db.Productos.AsNoTracking().AsQueryable();
        var texto = f.Buscar?.Trim();
        if (!string.IsNullOrEmpty(texto)) q = q.Where(p => p.Codigo.Contains(texto) || p.Nombre.Contains(texto));
        if (f.CategoriaId.HasValue) q = q.Where(p => p.CategoriaId == f.CategoriaId.Value);
        if (f.MarcaId.HasValue) q = q.Where(p => p.MarcaId == f.MarcaId.Value);
        if (f.Activo.HasValue) q = q.Where(p => p.Activo == f.Activo.Value);
        var total = await q.CountAsync();
        var pagina = Math.Min(f.Pagina, Math.Max(1, (total + 24) / 25));
        var filas = await q.Include(p => p.Categoria).Include(p => p.Marca).OrderBy(p => p.Codigo)
            .Skip((pagina - 1) * 25).Take(25).ToListAsync();
        return new ResultadoProductos { Total = total, Pagina = pagina, Filas = filas.Select(Fila).ToList() };
    }
    public async Task<List<FilaProducto>> AlertasAsync() =>
        (await db.Productos.AsNoTracking().Include(p => p.Categoria).Include(p => p.Marca)
            .Where(p => p.Activo && p.ExistenciaActual <= p.ExistenciaMinima)
            .OrderBy(p => p.Codigo).ToListAsync()).Select(Fila).ToList();
    public async Task CargarFiltrosAsync(FiltroProductosViewModel f)
    {
        f.Categorias = await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre)
            .Select(c => new SelectListItem(c.Nombre + (c.Activo ? "" : " (inactiva)"), c.CategoriaId.ToString())).ToListAsync();
        f.Marcas = await db.Marcas.AsNoTracking().OrderBy(m => m.Nombre)
            .Select(m => new SelectListItem(m.Nombre + (m.Activo ? "" : " (inactiva)"), m.MarcaId.ToString())).ToListAsync();
    }
    public async Task CargarOpcionesAsync(ProductoViewModel m)
    {
        // Solo se mantiene una opción inactiva cuando ya pertenece al producto guardado.
        var actual = m.Id > 0 ? await db.Productos.AsNoTracking().SingleOrDefaultAsync(p => p.ProductoId == m.Id) : null;
        m.ImagenVersion = actual?.ImagenVersion;
        var categoriaActual = actual?.CategoriaId ?? 0;
        var marcaActual = actual?.MarcaId ?? 0;
        m.Categorias = await db.Categorias.AsNoTracking().Where(c => c.Activo || c.CategoriaId == categoriaActual)
            .OrderBy(c => c.Nombre).Select(c => new SelectListItem(c.Nombre + (c.Activo ? "" : " (inactiva; asociación actual)"), c.CategoriaId.ToString())).ToListAsync();
        m.Marcas = await db.Marcas.AsNoTracking().Where(r => r.Activo || r.MarcaId == marcaActual)
            .OrderBy(r => r.Nombre).Select(r => new SelectListItem(r.Nombre + (r.Activo ? "" : " (inactiva; asociación actual)"), r.MarcaId.ToString())).ToListAsync();
    }
    public async Task<ProductoViewModel?> ObtenerAsync(int id)
    {
        var p = await db.Productos.AsNoTracking().SingleOrDefaultAsync(p => p.ProductoId == id);
        return p is null ? null : new ProductoViewModel
        {
            Id = id, Version = Version(p), Codigo = p.Codigo, Nombre = p.Nombre, Descripcion = p.Descripcion,
            CategoriaId = p.CategoriaId, MarcaId = p.MarcaId, CostoReferencia = p.CostoReferencia,
            PrecioVenta = p.PrecioVenta, Activo = p.Activo, ImagenVersion = p.ImagenVersion
        };
    }
    public async Task<MinimoViewModel?> ObtenerMinimoAsync(int id)
    {
        var p = await db.Productos.AsNoTracking().SingleOrDefaultAsync(p => p.ProductoId == id);
        return p is null ? null : new MinimoViewModel { Id = id, Nombre = p.Nombre, Version = Version(p), ExistenciaMinima = p.ExistenciaMinima };
    }
    public async Task GuardarAsync(ProductoViewModel m, ClaimsPrincipal actor)
    {
        m.Codigo = m.Codigo?.Trim() ?? ""; m.Nombre = m.Nombre?.Trim() ?? "";
        m.Descripcion = OperacionInventario.Opcional(m.Descripcion);
        OperacionInventario.Validar(m);
        if (m.QuitarImagen && m.ArchivoImagen is not null)
            throw new ReglaNegocioException("Seleccione una nueva imagen o marque quitar la actual, pero no ambas opciones.");
        var nuevaImagen = m.ArchivoImagen is null ? ((byte[] Contenido, string Tipo)?)null
            : await ImagenesProducto.PrepararAsync(m.ArchivoImagen);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarProductos, async () =>
        {
            var nuevo = m.Id == 0;
            var p = nuevo ? new Producto() : await db.Productos.SingleOrDefaultAsync(p => p.ProductoId == m.Id)
                ?? throw new ReglaNegocioException("El producto no existe.");
            if (!nuevo) versiones.Verificar(m.Version, "Producto", m.Id, Datos(p));
            if (await db.Productos.AnyAsync(p => p.Codigo == m.Codigo && p.ProductoId != m.Id))
                throw new ReglaNegocioException("Ya existe un producto con ese código.");
            var categoria = await db.Categorias.SingleOrDefaultAsync(c => c.CategoriaId == m.CategoriaId);
            var marca = await db.Marcas.SingleOrDefaultAsync(r => r.MarcaId == m.MarcaId);
            if (categoria is null || (!categoria.Activo && (nuevo || p.CategoriaId != m.CategoriaId)))
                throw new ReglaNegocioException("Seleccione una categoría activa para una nueva asignación.");
            if (marca is null || (!marca.Activo && (nuevo || p.MarcaId != m.MarcaId)))
                throw new ReglaNegocioException("Seleccione una marca activa para una nueva asignación.");
            p.Codigo = m.Codigo; p.Nombre = m.Nombre; p.Descripcion = m.Descripcion;
            p.CategoriaId = m.CategoriaId; p.MarcaId = m.MarcaId;
            p.CostoReferencia = m.CostoReferencia!.Value; p.PrecioVenta = m.PrecioVenta!.Value;
            if (nuevaImagen.HasValue || m.QuitarImagen)
            {
                var imagen = nuevo ? null : await db.ImagenesProductos.SingleOrDefaultAsync(i => i.ProductoId == p.ProductoId);
                if (m.QuitarImagen)
                {
                    if (imagen is not null) db.ImagenesProductos.Remove(imagen);
                    p.ImagenVersion = null;
                }
                else
                {
                    imagen ??= new ImagenProducto { Producto = p };
                    imagen.Contenido = nuevaImagen!.Value.Contenido;
                    imagen.TipoContenido = nuevaImagen.Value.Tipo;
                    p.Imagen = imagen;
                    p.ImagenVersion = Guid.NewGuid();
                }
            }
            if (nuevo) db.Productos.Add(p); // Existencias actual y mínima comienzan en cero.
            await db.SaveChangesAsync();
            operacion.Auditar(actor, nuevo ? "CreacionProducto" : "ModificacionProducto", "Producto", p.ProductoId,
                "Se guardaron los datos del producto sin modificar sus existencias." +
                (nuevaImagen.HasValue ? " Se actualizó la imagen." : m.QuitarImagen ? " Se quitó la imagen." : ""));
        });
    }
    public Task<ImagenProducto?> ObtenerImagenAsync(int id) =>
        db.ImagenesProductos.AsNoTracking().SingleOrDefaultAsync(i => i.ProductoId == id);

    public async Task CambiarEstadoAsync(EstadoRegistroViewModel m, ClaimsPrincipal actor)
    {
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.AdministrarProductos, async () =>
        {
            var p = await db.Productos.SingleOrDefaultAsync(p => p.ProductoId == m.Id)
                ?? throw new ReglaNegocioException("El producto no existe.");
            versiones.Verificar(m.Version, "Producto", m.Id, Datos(p));
            if (p.Activo == m.Activo!.Value) throw new ReglaNegocioException("El producto ya tiene ese estado.");
            p.Activo = m.Activo.Value;
            operacion.Auditar(actor, p.Activo ? "ActivacionProducto" : "DesactivacionProducto", "Producto", p.ProductoId,
                p.Activo ? "Se activó el producto." : "Se desactivó el producto conservando su historial.");
        });
    }
    public async Task GuardarMinimoAsync(MinimoViewModel m, ClaimsPrincipal actor)
    {
        OperacionInventario.Validar(m);
        await operacion.EjecutarAsync(actor, PermisosSistema.ConfigurarMinimos, async () =>
        {
            var p = await db.Productos.SingleOrDefaultAsync(p => p.ProductoId == m.Id)
                ?? throw new ReglaNegocioException("El producto no existe.");
            versiones.Verificar(m.Version, "Producto", m.Id, Datos(p));
            var anterior = p.ExistenciaMinima;
            p.ExistenciaMinima = m.ExistenciaMinima!.Value;
            operacion.Auditar(actor, "ConfiguracionMinimo", "Producto", p.ProductoId,
                $"Existencia mínima: {anterior} → {p.ExistenciaMinima}. La existencia actual no cambió.");
        });
    }
}
