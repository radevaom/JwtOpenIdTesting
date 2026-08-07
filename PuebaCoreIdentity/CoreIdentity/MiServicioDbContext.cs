using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;


namespace PuebaCoreIdentity.CoreIdentity
{
    public class ApplicationDbContext
        : IdentityDbContext<UsuarioMiServicio>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
    }
}
