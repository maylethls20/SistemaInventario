using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaInventario.Data;
using SistemaInventario.Models;
using SistemaInventario.Data.Inicializacion;
using SistemaInventario.Configuracion;



var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
        options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<InicializadorSeguridad>();
builder.Services.AddScoped<InicializadorAdministrador>();
builder.Services.Configure<AdministradorInicialOptions>(
    builder.Configuration.GetSection(
        AdministradorInicialOptions.Seccion));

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
