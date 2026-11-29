using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.ViewModels;

namespace SistemaInventario.Servicios
{
    public class ServicioExistencias(ApplicationDbContext context)
    {
        public async Task<List<ExistenciaViewModel>> ConsultarAsync()
        {
            return await context.Productos  //aqui se hace la consulta a la base de datos para obtener las existencias de los productos con LINQ y se proyecta a la clase ExistenciaViewModel
                .AsNoTracking()
                .OrderBy(p => p.Codigo)
                .Select(p => new ExistenciaViewModel
                {
                    ProductoId = p.ProductoId,
                    Codigo = p.Codigo,
                    Nombre = p.Nombre,
                    Categoria = p.Categoria.Nombre,
                    Marca = p.Marca.Nombre,
                    ExistenciaActual = p.ExistenciaActual,
                    Activo = p.Activo
                })
                .ToListAsync();
        }
    }
}