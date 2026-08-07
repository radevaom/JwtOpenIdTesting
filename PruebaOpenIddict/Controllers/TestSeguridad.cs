using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;

namespace PruebaOpenIddict.Controllers;

[ApiController]
[Route("api/[controller]")]
// Obligamos a que requiera autorización validada por OpenIddict
[Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
public class TestSeguridadController : ControllerBase
{
    [HttpGet("perfil")]
    public IActionResult GetPerfilSecreto()
    {
        // Si el usuario llega acá, es porque su token es válido.
        // Vamos a extraer el "Subject" (ID del usuario) y su "Name" desde el JWT
        var userId = User.FindFirst(OpenIddict.Abstractions.OpenIddictConstants.Claims.Subject)?.Value;
        var userName = User.Identity?.Name;

        return Ok(new
        {
            Mensaje = "¡Éxito! Estás viendo un endpoint protegido.",
            UsuarioId = userId,
            Nombre = userName
        });
    }
}