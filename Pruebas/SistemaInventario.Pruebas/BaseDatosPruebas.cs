using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SistemaInventario.Data;
using SistemaInventario.Data.Inicializacion;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Seguridad.Autorizacion;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.Configuracion;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Correo;
using Microsoft.AspNetCore.DataProtection;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SistemaInventario.Pruebas;

// Crea una base de datos SQL Server exclusiva para pruebas, aplica las migraciones del proyecto
// y registra los mismos servicios y políticas que Program.cs.
//
// Cadena de conexión, en este orden:
// 1. Variable de entorno SISTEMAINVENTARIO_PRUEBAS_BD.
// 2. La misma conexión DefaultConnection de la aplicación (secretos de usuario o appsettings.json),
//    cambiando el nombre de la base por SistemaInventarioPruebas.
// ¡La base de pruebas se elimina y se vuelve a crear en cada ejecución!
public sealed class BaseDatosPruebas : IAsyncLifetime
{
    public const string NombreBasePruebas = "SistemaInventarioPruebas";

    public ServiceProvider Servicios { get; private set; } = null!;
    public InterruptorAuditoria Interruptor { get; } = new();
    public string AdministradorId { get; private set; } = "";
    public string EncargadoId { get; private set; } = "";
    public string ConsultaId { get; private set; } = "";
    public int CategoriaId { get; private set; }
    public int MarcaId { get; private set; }

    public ClaimsPrincipal Administrador => Actor(AdministradorId);
    public ClaimsPrincipal Encargado => Actor(EncargadoId);
    public ClaimsPrincipal Consulta => Actor(ConsultaId);

    public async Task InitializeAsync()
    {
        var cadena = ObtenerCadenaConexion();
        ValidarBasePruebas(cadena);

        var servicios = new ServiceCollection();
        servicios.AddLogging();
        servicios.AddDataProtection().UseEphemeralDataProtectionProvider();
        servicios.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));
        servicios.Configure<RecuperacionCuentaOptions>(o =>
        {
            o.Habilitada = true;
            o.UrlPublica = "https://inventario.example.invalid";
        });
        servicios.AddSingleton<EmisorCorreoPruebas>();
        servicios.AddSingleton<IEmisorCorreoCuenta>(sp => sp.GetRequiredService<EmisorCorreoPruebas>());
        servicios.AddScoped<ServicioRecuperacionCuenta>();
        servicios.AddScoped<ServicioUsuarios>();
        servicios.AddScoped<ServicioEdicionUsuarios>();
        servicios.AddScoped<ServicioConsultasMovimientos>();
        servicios.AddSingleton(Interruptor);
        servicios.AddSingleton<InterceptorFallaAuditoria>();
        servicios.AddDbContext<ApplicationDbContext>((sp, o) => o
            .UseSqlServer(cadena)
            .AddInterceptors(sp.GetRequiredService<InterceptorFallaAuditoria>()));
        servicios.AddIdentityCore<ApplicationUser>(o =>
            {
                o.Stores.MaxLengthForKeys = 128;
                o.Password.RequiredLength = 8;
            })
            .AddRoles<ApplicationRole>()
            .AddErrorDescriber<ErroresIdentityEspanol>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        servicios.AddAuthorizationCore(options =>
        {
            foreach (var permiso in CatalogoPermisos.Todos)
                options.AddPolicy(permiso.Codigo, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.AddRequirements(new RequisitoPermiso(permiso.Codigo));
                });
        });
        servicios.AddScoped<IAuthorizationHandler, ManejadorPermiso>();
        servicios.AddScoped<InicializadorSeguridad>();
        servicios.AddScoped<OperacionInventario>();
        servicios.AddScoped<NucleoMovimientos>();
        servicios.AddScoped<ServicioEntradas>();
        servicios.AddScoped<ServicioSalidas>();
        servicios.AddScoped<ServicioDevoluciones>();
        servicios.AddScoped<ServicioAjustes>();
        servicios.AddScoped<ServicioAnulaciones>();
        Servicios = servicios.BuildServiceProvider();

        await using var scope = Servicios.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<InicializadorSeguridad>().InicializarAsync();

        AdministradorId = await CrearUsuarioAsync(db, "admin.pruebas", RolesSistema.Administrador);
        EncargadoId = await CrearUsuarioAsync(db, "encargado.pruebas", RolesSistema.EncargadoInventario);
        ConsultaId = await CrearUsuarioAsync(db, "consulta.pruebas", RolesSistema.Consulta);

        var categoria = new Categoria { Nombre = "Categoría de pruebas" };
        var marca = new Marca { Nombre = "Marca de pruebas" };
        db.AddRange(categoria, marca);
        await db.SaveChangesAsync();
        CategoriaId = categoria.CategoriaId;
        MarcaId = marca.MarcaId;
    }

    public async Task DisposeAsync()
    {
        if (Servicios is not null) await Servicios.DisposeAsync();
    }

    internal static void ValidarBasePruebas(string cadena)
    {
        // Comprobar el catálogo antes de abrir conexiones o eliminar la base. La palabra
        // "Pruebas" en el servidor, usuario, contraseña u otra opción no autoriza el borrado.
        var conexion = new SqlConnectionStringBuilder(cadena);
        if (!string.Equals(conexion.InitialCatalog, NombreBasePruebas, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Las pruebas solo pueden ejecutarse sobre la base '{NombreBasePruebas}'.");
    }

    private static string ObtenerCadenaConexion()
    {
        var variable = Environment.GetEnvironmentVariable("SISTEMAINVENTARIO_PRUEBAS_BD");
        if (!string.IsNullOrWhiteSpace(variable)) return variable;

        // Busca la carpeta de la aplicación (donde está SistemaInventario.csproj) subiendo desde bin.
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "SistemaInventario.csproj")))
            carpeta = carpeta.Parent;

        var configuracion = new ConfigurationBuilder();
        if (carpeta is not null)
        {
            configuracion.AddJsonFile(Path.Combine(carpeta.FullName, "appsettings.json"), optional: true);
            configuracion.AddJsonFile(Path.Combine(carpeta.FullName, "appsettings.Development.json"), optional: true);
        }
        // Mismo UserSecretsId que SistemaInventario.csproj.
        configuracion.AddUserSecrets("aspnet-SistemaInventario-052a206f-9609-4b4c-b3d3-ee0bd4a85ff6");

        var cadenaAplicacion = configuracion.Build().GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "No se encontró la cadena DefaultConnection de la aplicación. " +
                "Defina la variable de entorno SISTEMAINVENTARIO_PRUEBAS_BD.");

        var constructor = new SqlConnectionStringBuilder(cadenaAplicacion)
        {
            InitialCatalog = NombreBasePruebas,
            MultipleActiveResultSets = false
        };
        return constructor.ConnectionString;
    }

    public static ClaimsPrincipal Actor(string usuarioId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, usuarioId)], "Pruebas"));

    private static async Task<string> CrearUsuarioAsync(ApplicationDbContext db, string nombre, string rol)
    {
        var usuario = new ApplicationUser
        {
            UserName = nombre,
            NormalizedUserName = nombre.ToUpperInvariant(),
            Email = nombre + "@pruebas.local",
            NormalizedEmail = (nombre + "@pruebas.local").ToUpperInvariant(),
            Nombre = nombre,
            Activo = true,
            SecurityStamp = Guid.NewGuid().ToString()
        };
        // Credencial pública solo de cuentas efímeras de SistemaInventarioPruebas, para comprobaciones de navegador.
        usuario.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(usuario, "Solo-Pruebas1!");
        db.Users.Add(usuario);
        var rolId = await db.Roles.Where(r => r.Name == rol).Select(r => r.Id).SingleAsync();
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = usuario.Id, RoleId = rolId });
        await db.SaveChangesAsync();
        return usuario.Id;
    }
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionBaseDatos : ICollectionFixture<BaseDatosPruebas>
{
    public const string Nombre = "Base de datos SQL Server";
}

public sealed class InterruptorAuditoria
{
    public volatile bool Fallar;
}

// Simula una falla al guardar la auditoría para comprobar que la transacción se revierte completa.
public sealed class InterceptorFallaAuditoria(InterruptorAuditoria interruptor) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (interruptor.Fallar && eventData.Context is not null
            && eventData.Context.ChangeTracker.Entries<RegistroAuditoria>().Any(e => e.State == EntityState.Added))
            throw new InvalidOperationException("Falla simulada al guardar la auditoría.");
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
