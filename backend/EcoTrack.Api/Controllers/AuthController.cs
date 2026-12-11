using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EcoTrack.Api.Contracts;
using EcoTrack.Api.Models;
using EcoTrack.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signInManager,
    RoleManager<ApplicationRole> rolesManager,
    JwtTokenService tokens) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var email = request.Email?.Trim() ?? "";
        var password = request.Password ?? "";
        if (email.Length == 0 || password.Length == 0)
            return Unauthorized(new { message = "Correo y contraseña son obligatorios." });

        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive) return Unauthorized();

        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!passwordResult.Succeeded) return Unauthorized();

        var userRoles = await users.GetRolesAsync(user);
        var permissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var roleName in userRoles)
        {
            var role = await rolesManager.FindByNameAsync(roleName);
            if (role is null) continue;
            foreach (var claim in await rolesManager.GetClaimsAsync(role))
                if (claim.Type == "permission") permissions.Add(claim.Value);
        }

        var (token, expiresAtUtc) = tokens.CreateToken(user, userRoles, permissions);
        return Ok(new
        {
            accessToken = token,
            tokenType = "Bearer",
            expiresAtUtc,
            user = new { user.Id, user.DisplayName, user.Email, roles = userRoles, permissions = permissions.ToArray() }
        });
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        var user = User;
        return Ok(new
        {
            id = user.FindFirst("sub")?.Value,
            displayName = user.FindFirst("display_name")?.Value,
            email = user.FindFirst(JwtRegisteredClaimNames.Email)?.Value,
            roles = user.FindAll("role").Select(claim => claim.Value).ToArray(),
            permissions = user.FindAll("permission").Select(claim => claim.Value).Distinct().ToArray()
        });
    }
}
