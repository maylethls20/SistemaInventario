using Microsoft.AspNetCore.Authorization;

namespace SistemaInventario.Seguridad.Autorizacion
{
    public class RequisitoPermiso(string codigo)
        : IAuthorizationRequirement
    {
        public string Codigo { get; } = codigo;
    }
}