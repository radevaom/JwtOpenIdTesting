using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using System.Security.Claims;

namespace PruebaOpenIddict.Controllers;

[ApiController]
public class AuthorizationController : ControllerBase
{
    private readonly UserManager<Usuario> _userManager;
    private readonly SignInManager<Usuario> _signInManager;
    private readonly IOpenIddictScopeManager _scopeManager;

    public AuthorizationController(
        UserManager<Usuario> userManager,
        SignInManager<Usuario> signInManager,
        IOpenIddictScopeManager scopeManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _scopeManager = scopeManager;
    }

    [HttpPost("connect/token"), IgnoreAntiforgeryToken]
    [Produces("application/json")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("No se pudo obtener la solicitud de OpenIddict.");

        // =========================================================================
        // 1. FLUJO DE PASSWORD (Usuario + Contraseña de ASP.NET Core Identity)
        // =========================================================================
        if (request.IsPasswordGrantType())
        {
            var user = await _userManager.FindByNameAsync(request.Username!);
            if (user is null)
            {
                return Forbid(
                    authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    properties: new AuthenticationProperties
                    {
                        Parameters =
                        {
                            [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "El usuario o la contraseña son incorrectos."
                        }
                    });
            }

            // Validar la contraseña usando SignInManager
            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password!, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                return Forbid(
                    authenticationSchemes: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                    properties: new AuthenticationProperties
                    {
                        Parameters =
                        {
                            [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.InvalidGrant,
                            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = "El usuario o la contraseña son incorrectos."
                        }
                    });
            }

            // Crear el ClaimsPrincipal basándose en ASP.NET Core Identity
            var principal = await _signInManager.CreateUserPrincipalAsync(user);

            principal.SetClaim(OpenIddictConstants.Claims.Subject, await _userManager.GetUserIdAsync(user));
            principal.SetClaim(OpenIddictConstants.Claims.Name, await _userManager.GetUserNameAsync(user));

            // Asignar los Scopes permitidos al Principal
            principal.SetScopes(request.GetScopes());

            // Indicar qué Claims deben viajar dentro del JWT de Access Token o ID Token
            foreach (var claim in principal.Claims)
            {
                claim.SetDestinations(GetDestinations(claim, principal));
            }

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        // =========================================================================
        // 2. FLUJO CLIENT CREDENTIALS (Comunicación entre Servicios / APIs)
        // =========================================================================
        else if (request.IsClientCredentialsGrantType())
        {
            var identity = new ClaimsIdentity(
                authenticationType: TokenValidationParameters.DefaultAuthenticationType,
                nameType: OpenIddictConstants.Claims.Name,
                roleType: OpenIddictConstants.Claims.Role);

            // 1. Claim Subject (ID del cliente)
            var subClaim = new Claim(OpenIddictConstants.Claims.Subject, request.ClientId!);
            subClaim.SetDestinations(
                OpenIddictConstants.Destinations.AccessToken,
                OpenIddictConstants.Destinations.IdentityToken);
            identity.AddClaim(subClaim);

            // 2. Claim Name (Nombre/ID del cliente)
            var nameClaim = new Claim(OpenIddictConstants.Claims.Name, request.ClientId!);
            nameClaim.SetDestinations(OpenIddictConstants.Destinations.AccessToken);
            identity.AddClaim(nameClaim);

            var principal = new ClaimsPrincipal(identity);
            principal.SetScopes(request.GetScopes());

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }
        return BadRequest(new { error = "El tipo de concesión solicitado no está soportado." });
    }

    /// <summary>
    /// Determina en qué token se publicará cada Claim (Access Token y/o ID Token)
    /// </summary>
    private static IEnumerable<string> GetDestinations(Claim claim, ClaimsPrincipal principal)
    {
        // En IdentityToken siempre incluimos información básica de perfil
        switch (claim.Type)
        {
            case OpenIddictConstants.Claims.Name:
            case OpenIddictConstants.Claims.Email:
            case OpenIddictConstants.Claims.Role:
                yield return OpenIddictConstants.Destinations.AccessToken;
                yield return OpenIddictConstants.Destinations.IdentityToken;
                break;

            case OpenIddictConstants.Claims.Subject:
                yield return OpenIddictConstants.Destinations.AccessToken;
                yield return OpenIddictConstants.Destinations.IdentityToken;
                break;

            default:
                yield return OpenIddictConstants.Destinations.AccessToken;
                break;
        }
    }
}