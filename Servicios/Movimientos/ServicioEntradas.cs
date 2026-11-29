using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Models.Enums;
using SistemaInventario.Seguridad;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.ViewModels.Movimientos;

namespace SistemaInventario.Servicios.Movimientos;

// RF-010: compras e inventario inicial.
public sealed class ServicioEntradas(ApplicationDbContext db, NucleoMovimientos nucleo)
{
    public async Task CargarOpcionesAsync(EntradaViewModel m)
    {
        m.Productos = await OpcionesProductos.ActivosAsync(db);
        m.Proveedores = await db.Proveedores.AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new SelectListItem(p.Nombre + " (" + p.Identificacion + ")", p.ProveedorId.ToString()))
            .ToListAsync();
    }

    public async Task<int> RegistrarAsync(EntradaViewModel m, ClaimsPrincipal actor)
    {
        if (m.Tipo is not (TipoMovimiento.Compra or TipoMovimiento.InventarioInicial))
            throw new ReglaNegocioException("Seleccione el tipo de entrada: compra o inventario inicial.");
        var tipo = m.Tipo.Value;
        var referencia = NucleoMovimientos.Obligatorio(m.Referencia, "Referencia", 100);
        var lineas = NucleoMovimientos.ValidarLineas(m.Lineas);
        if (tipo == TipoMovimiento.Compra && m.ProveedorId is not > 0)
            throw new ReglaNegocioException("Seleccione el proveedor de la compra.");

        return await nucleo.RegistrarAsync(
            actor,
            PermisosSistema.RegistrarEntradas,
            m.ClaveOperacion,
            tipo == TipoMovimiento.Compra ? "RegistroCompra" : "RegistroInventarioInicial",
            async () =>
            {
                int? proveedorId = null;
                if (tipo == TipoMovimiento.Compra)
                {
                    // Conservar la lectura hasta el commit: una desactivación concurrente
                    // debe esperar a que se confirme o revierta la compra.
                    var proveedor = await db.Proveedores
                        .FromSql($"SELECT * FROM [dbo].[Proveedores] WITH (HOLDLOCK) WHERE [ProveedorId] = {m.ProveedorId}")
                        .AsNoTracking()
                        .SingleOrDefaultAsync()
                        ?? throw new ReglaNegocioException("El proveedor seleccionado no existe.");
                    if (!proveedor.Activo)
                        throw new ReglaNegocioException($"El proveedor {proveedor.Nombre} está inactivo. Las compras requieren un proveedor activo.");
                    proveedorId = proveedor.ProveedorId;
                }

                var productos = await nucleo.BloquearProductosAsync(lineas.Select(l => l.ProductoId));
                var errores = new List<string>();
                foreach (var (productoId, _) in lineas)
                {
                    var producto = productos[productoId];
                    if (!producto.Activo)
                        errores.Add($"El producto {NucleoMovimientos.Texto(producto)} está inactivo y no puede recibir entradas.");
                    else if (tipo == TipoMovimiento.InventarioInicial && await nucleo.ImpideInventarioInicialAsync(productoId))
                        errores.Add($"El producto {NucleoMovimientos.Texto(producto)} ya tiene inventario inicial vigente u otros movimientos. " +
                            "El inventario inicial solo se permite antes de cualquier otro movimiento.");
                }
                if (errores.Count > 0)
                    throw new ReglaNegocioException("No se registró la entrada. " + string.Join(" ", errores));

                var movimiento = new Movimiento
                {
                    TipoMovimiento = tipo,
                    ProveedorId = proveedorId,
                    ReferenciaDocumento = referencia
                };
                foreach (var (productoId, cantidad) in lineas)
                    movimiento.Detalles.Add(NucleoMovimientos.Aplicar(productos[productoId], cantidad, 1));
                return movimiento;
            },
            mov => $"{(tipo == TipoMovimiento.Compra ? "Compra" : "Inventario inicial")} con referencia {referencia}: " +
                $"{mov.Detalles.Count} producto(s), {mov.Detalles.Sum(d => d.Cantidad)} unidad(es).");
    }
}

internal static class OpcionesProductos
{
    public static Task<List<SelectListItem>> ActivosAsync(ApplicationDbContext db) => CargarAsync(db, soloActivos: true);

    public static Task<List<SelectListItem>> TodosAsync(ApplicationDbContext db) => CargarAsync(db, soloActivos: false);

    private static async Task<List<SelectListItem>> CargarAsync(ApplicationDbContext db, bool soloActivos)
    {
        var productos = await db.Productos.AsNoTracking()
            .Where(p => !soloActivos || p.Activo)
            .OrderBy(p => p.Codigo)
            .Select(p => new { p.ProductoId, p.Codigo, p.Nombre, p.ExistenciaActual, p.Activo })
            .ToListAsync();
        return productos
            .Select(p => new SelectListItem(
                $"{p.Codigo} - {p.Nombre} (existencia: {p.ExistenciaActual}){(p.Activo ? "" : " (inactivo)")}",
                p.ProductoId.ToString()))
            .ToList();
    }
}
