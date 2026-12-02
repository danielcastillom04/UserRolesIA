using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using UserRolesIA.DTOs.Auth;
using UserRolesIA.Models;

namespace UserRolesIA.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<Users> userManager,
    SignInManager<Users> signInManager,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Unauthorized();

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
            return Unauthorized();

        var jwt = configuration.GetSection("Jwt");
        var key = jwt["Key"] ?? string.Empty;
        if (Encoding.UTF8.GetByteCount(key) < 32)
            return Problem("La clave JWT debe tener al menos 32 bytes.", statusCode: StatusCodes.Status500InternalServerError);

        if (!int.TryParse(jwt["ExpiresInMinutes"], out var expiresInMinutes) || expiresInMinutes <= 0)
            expiresInMinutes = 60;

        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(expiresInMinutes);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.FullName)
        };
        var roles = await userManager.GetRolesAsync(user);
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256));

        return Ok(new LoginResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAtUtc = expiresAt
        });
    }
}
