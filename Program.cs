using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Configuracion;
using SistemaInventario.Data;
using SistemaInventario.Data.Inicializacion;
using SistemaInventario.Models;
using SistemaInventario.Servicios;
using SistemaInventario.Seguridad;
using Microsoft.AspNetCore.Authorization;
using SistemaInventario.Seguridad.Autorizacion;




var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services
    .AddIdentity<ApplicationUser, ApplicationRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<InicializadorSeguridad>();
builder.Services.AddScoped<InicializadorAdministrador>();
builder.Services.Configure<AdministradorInicialOptions>(
    builder.Configuration.GetSection(
        AdministradorInicialOptions.Seccion));
builder.Services.AddScoped<ServicioAutenticacion>();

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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
