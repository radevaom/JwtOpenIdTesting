using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace PruebaOpenIddict.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
    private readonly UserManager<Usuario> _userManager;

    public AccountController(UserManager<Usuario> userManager)
    {
        _userManager = userManager;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto model)
    {
        var user = new Usuario
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            return BadRequest(result.Errors);
        }

        return Ok(new { message = "Usuario creado exitosamente.", userId = user.Id });
    }
}

public record RegisterDto(string Email, string Password);