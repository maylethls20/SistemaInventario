using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Pruebas;
using SistemaInventario.Seguridad;

if (args.Length != 1 || args[0] != "--recrear-base-pruebas")
{
    Console.Error.WriteLine("Use --recrear-base-pruebas para reemplazar exclusivamente SistemaInventarioPruebas con datos ficticios.");
    return 1;
}

await using var basePruebas = new DatosTemporales();
await basePruebas.Base.InitializeAsync(); // Valida el nombre de la base ANTES de eliminarla.
await using var scope = basePruebas.Base.Servicios.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
for (var i = 1; i <= 5; i++)
{
    var usuario = new ApplicationUser { UserName = $"consulta.rnf{i}", Nombre = $"Consulta RNF {i}", Activo = true };
    // Clave pública exclusiva de datos ficticios; nunca usar estas cuentas en producción.
    var creacion = await usuarios.CreateAsync(usuario, "Solo-Pruebas1!");
    if (!creacion.Succeeded) throw new InvalidOperationException("No se pudo crear la cuenta de prueba.");
    var rol = await usuarios.AddToRoleAsync(usuario, RolesSistema.Consulta);
    if (!rol.Succeeded) throw new InvalidOperationException("No se pudo asignar el rol de prueba.");
}
db.Proveedores.Add(new Proveedor { Identificacion = "RNF-001", Nombre = "Proveedor de pruebas" });
for (var i = 1; i <= 1000; i++)
    db.Productos.Add(new Producto
    {
        Codigo = $"RNF-{i:0000}", Nombre = $"Producto de prueba {i:0000}",
        CategoriaId = basePruebas.Base.CategoriaId, MarcaId = basePruebas.Base.MarcaId,
        CostoReferencia = 1000, PrecioVenta = 1500, Activo = true
    });
await db.SaveChangesAsync();
Console.WriteLine("SistemaInventarioPruebas: 1.000 productos y cinco cuentas consulta.rnf1 a consulta.rnf5.");
return 0;

sealed class DatosTemporales : IAsyncDisposable
{
    public BaseDatosPruebas Base { get; } = new();
    public async ValueTask DisposeAsync() => await Base.DisposeAsync();
}
