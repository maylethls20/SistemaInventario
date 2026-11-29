using Microsoft.AspNetCore.Identity;
using SistemaInventario.Models;

namespace SistemaInventario.Servicios
{
    public class ServicioAutenticacion(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        public async Task<bool> IniciarSesionAsync(
            string usuario,
            string contrasena)
        {
            if (string.IsNullOrWhiteSpace(usuario) ||
                string.IsNullOrWhiteSpace(contrasena))
            {
                return false;
            }

            var cuenta = await userManager.FindByNameAsync(usuario.Trim());

            if (cuenta is null || !cuenta.Activo)
            {
                return false;
            }

            var roles = await userManager.GetRolesAsync(cuenta);

            if (roles.Count == 0)
            {
                return false;
            }

            var resultado = await signInManager.PasswordSignInAsync(
                cuenta,
                contrasena,
                isPersistent: false,
                lockoutOnFailure: true);

            return resultado.Succeeded;
        }

        public Task CerrarSesionAsync()
        {
            return signInManager.SignOutAsync();
        }
    }
}