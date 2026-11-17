using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using SistemaInventario.Models;

namespace SistemaInventario.Seguridad
{
    public class EventosCookieAutenticacion(
        UserManager<ApplicationUser> userManager)
        : CookieAuthenticationEvents
    {
        public override async Task ValidatePrincipal(
            CookieValidatePrincipalContext context)
        {
            await SecurityStampValidator.ValidatePrincipalAsync(context);

            if (context.Principal?.Identity?.IsAuthenticated != true)
            {
                return;
            }

            var usuario = await userManager.GetUserAsync(context.Principal);

            if (usuario is null || !usuario.Activo)
            {
                await RechazarSesionAsync(context);
                return;
            }

            var roles = await userManager.GetRolesAsync(usuario);

            if (roles.Count == 0)
            {
                await RechazarSesionAsync(context);
            }
        }

        private static async Task RechazarSesionAsync(
            CookieValidatePrincipalContext context)
        {
            context.RejectPrincipal();

            await context.HttpContext.SignOutAsync(
                IdentityConstants.ApplicationScheme);
        }
    }
}