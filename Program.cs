using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Configuracion;
using SistemaInventario.Data;
using SistemaInventario.Data.Inicializacion;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;
using SistemaInventario.Seguridad.Autorizacion;
using SistemaInventario.Servicios;
using SistemaInventario.Servicios.Infraestructura;
using SistemaInventario.Servicios.Movimientos;
using SistemaInventario.Servicios.Correo;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services
    .AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;
        options.Password.RequiredLength = 8;
        options.Stores.MaxLengthForKeys = 128; // Coincide con las migraciones existentes.
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<ErroresIdentityEspanol>()
    .AddDefaultTokenProviders();

builder.Services.AddControllersWithViews(options =>
{
    // Mensajes de enlace de datos en español (por ejemplo, cantidades con decimales o texto).
    var mensajes = options.ModelBindingMessageProvider;
    mensajes.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
    mensajes.SetValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
    mensajes.SetValueMustBeANumberAccessor(campo => $"El campo {campo} debe ser un número válido.");
    mensajes.SetValueMustNotBeNullAccessor(valor => $"El valor '{valor}' no es válido.");
    mensajes.SetUnknownValueIsInvalidAccessor(campo => $"El valor indicado no es válido para {campo}.");
    mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
});

builder.Services.AddScoped<InicializadorSeguridad>();
builder.Services.AddScoped<InicializadorAdministrador>();

builder.Services.Configure<AdministradorInicialOptions>(
    builder.Configuration.GetSection(
        AdministradorInicialOptions.Seccion));

builder.Services.AddScoped<ServicioAutenticacion>();
builder.Services.AddOptions<RecuperacionCuentaOptions>()
    .Bind(builder.Configuration.GetSection(RecuperacionCuentaOptions.Seccion))
    .Validate(o => o.EsValida(), "Configure la URL HTTPS pública y el servicio SMTP antes de habilitar la recuperación.")
    .ValidateOnStart();
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));
builder.Services.AddScoped<IEmisorCorreoCuenta, EmisorCorreoCuenta>();
builder.Services.AddScoped<ServicioRecuperacionCuenta>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Demasiados intentos. Espere 15 minutos e inténtelo nuevamente.", ct);
    };
    o.AddPolicy("recuperacion", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "sin-direccion",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 15, Window = TimeSpan.FromMinutes(15), QueueLimit = 0, AutoReplenishment = true
        }));
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Cuenta/Login";
    options.LogoutPath = "/Cuenta/Logout";
    options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    options.EventsType = typeof(EventosCookieAutenticacion);
});

builder.Services.AddScoped<EventosCookieAutenticacion>();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

builder.Services.AddScoped<IAuthorizationHandler, ManejadorPermiso>();

builder.Services.AddAuthorization(options =>
{
    foreach (var permiso in CatalogoPermisos.Todos)
    {
        options.AddPolicy(permiso.Codigo, policy =>
        {
            policy.RequireAuthenticatedUser();

            policy.AddRequirements(
                new RequisitoPermiso(permiso.Codigo));
        });
    }
});

builder.Services.AddScoped<ServicioExistencias>();
builder.Services.AddScoped<ServicioUsuarios>();
builder.Services.AddScoped<ServicioEdicionUsuarios>();

builder.Services.AddScoped<VersionRegistro>();
builder.Services.AddScoped<OperacionInventario>();
builder.Services.AddScoped<ServicioRoles>();
builder.Services.AddScoped<ServicioCategorias>();
builder.Services.AddScoped<ServicioMarcas>();
builder.Services.AddScoped<ServicioProveedores>();
builder.Services.AddScoped<ServicioProductos>();
builder.Services.AddScoped<ServicioAuditoria>();
builder.Services.AddScoped<ServicioConsultasMovimientos>();

// Movimientos de inventario (RF-010, RF-011, RF-013, RF-018, RF-019).
builder.Services.AddScoped<NucleoMovimientos>();
builder.Services.AddScoped<ServicioEntradas>();
builder.Services.AddScoped<ServicioSalidas>();
builder.Services.AddScoped<ServicioDevoluciones>();
builder.Services.AddScoped<ServicioAjustes>();
builder.Services.AddScoped<ServicioAnulaciones>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var inicializadorSeguridad = scope.ServiceProvider
        .GetRequiredService<InicializadorSeguridad>();

    await inicializadorSeguridad.InicializarAsync();

    var inicializadorAdministrador = scope.ServiceProvider
        .GetRequiredService<InicializadorAdministrador>();

    await inicializadorAdministrador.InicializarAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
