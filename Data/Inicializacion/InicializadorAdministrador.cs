using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SistemaInventario.Configuracion;
using SistemaInventario.Models;
using SistemaInventario.Seguridad;

namespace SistemaInventario.Data.Inicializacion
{
    public class InicializadorAdministrador(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IOptions<AdministradorInicialOptions> opciones)
    {
        public async Task InicializarAsync()
        {
            var configuracion = opciones.Value;

            if (!configuracion.Habilitado)
            {
                return;
            }

            await using var transaccion =
                await context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var administradores = await userManager.GetUsersInRoleAsync(
                RolesSistema.Administrador);

            if (administradores.Count > 0)
            {
                return;
            }

            var nombre = configuracion.Nombre?.Trim();
            var usuario = configuracion.Usuario?.Trim();

            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 100)
            {
                throw new InvalidOperationException(
                    "El nombre del administrador es obligatorio y admite hasta 100 caracteres.");
            }

            if (string.IsNullOrWhiteSpace(usuario) || usuario.Length > 50)
            {
                throw new InvalidOperationException(
                    "El usuario del administrador es obligatorio y admite hasta 50 caracteres.");
            }

            if (string.IsNullOrWhiteSpace(configuracion.Contrasena) ||
                configuracion.Contrasena.Length < 8)
            {
                throw new InvalidOperationException(
                    "La contraseña inicial debe tener al menos 8 caracteres.");
            }

            var usuarioExistente = await userManager.FindByNameAsync(usuario);

            if (usuarioExistente is not null)
            {
                throw new InvalidOperationException(
                    "El nombre de usuario inicial ya está ocupado. No se modificó la cuenta existente.");
            }

            var administrador = new ApplicationUser
            {
                Nombre = nombre,
                UserName = usuario,
                Activo = true
            };

            var resultadoCreacion = await userManager.CreateAsync(
                administrador,
                configuracion.Contrasena);

            VerificarResultado(resultadoCreacion, "crear el administrador");

            var resultadoRol = await userManager.AddToRoleAsync(
                administrador,
                RolesSistema.Administrador);

            VerificarResultado(resultadoRol, "asignar el rol Administrador");

            await transaccion.CommitAsync();
        }

        private static void VerificarResultado(
            IdentityResult resultado,
            string operacion)
        {
            if (!resultado.Succeeded)
            {
                var codigos = string.Join(
                    ", ",
                    resultado.Errors.Select(e => e.Code));

                throw new InvalidOperationException(
                    $"No se pudo {operacion}. Códigos de error: {codigos}");
            }
        }
    }
}