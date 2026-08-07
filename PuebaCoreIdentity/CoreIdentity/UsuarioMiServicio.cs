using Microsoft.AspNetCore.Identity;

namespace PuebaCoreIdentity.CoreIdentity
{
    public class UsuarioMiServicio : IdentityUser
    {
        public string NombreCompleto { get; set; } = string.Empty;

        public string Legajo { get; set; } = string.Empty;

        public DateTime FechaABM { get; set; } = DateTime.Now;

        public string UsuarioABM { get; set; } = string.Empty;
    }
}
