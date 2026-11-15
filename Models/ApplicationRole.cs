using Microsoft.AspNetCore.Identity;

namespace SistemaInventario.Models
{
    public class ApplicationRole : IdentityRole
    {
        public string? Descripcion { get; set; }
    }
}