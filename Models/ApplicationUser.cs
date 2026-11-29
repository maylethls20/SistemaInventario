using Microsoft.AspNetCore.Identity;

namespace SistemaInventario.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string Nombre { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;
    }
}