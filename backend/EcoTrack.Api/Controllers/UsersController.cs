using System.ComponentModel.DataAnnotations;
using EcoTrack.Api.Contracts;
using EcoTrack.Api.Data;
using EcoTrack.Api.Models;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(
    AppDbContext database,
    UserManager<ApplicationUser> users,
    RoleManager<ApplicationRole> roles) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.UsersRead)]
    public async Task<IActionResult> GetAll()
    {
        var allUsers = await users.Users.OrderBy(user => user.DisplayName).ToListAsync();
        var response = new List<UserResponse>(allUsers.Count);
        foreach (var user in allUsers)
            response.Add(new UserResponse(user.Id, user.DisplayName, user.Email ?? "", (await users.GetRolesAsync(user)).ToArray()));
        return Ok(response);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.UsersCreate)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        var email = request.Email?.Trim() ?? "";
        var displayName = request.DisplayName?.Trim() ?? "";
        var roleName = request.Role?.Trim() ?? "";
        if (displayName.Length is < 2 or > 100 || !new EmailAddressAttribute().IsValid(email) ||
            request.Password is null || request.Password.Length < 10)
            return BadRequest(new { message = "Nombre, correo o contraseña no válidos. La contraseña debe tener al menos 10 caracteres." });
        if (roleName.Equals(SystemRoles.Admin, StringComparison.OrdinalIgnoreCase) &&
            !User.HasClaim("permission", Permissions.UsersRolesManage))
            return Forbid();
        if (await roles.FindByNameAsync(roleName) is null)
            return BadRequest(new { message = "El rol indicado no existe." });

        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = displayName, EmailConfirmed = true };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(new { message = string.Join(" ", created.Errors.Select(error => error.Description)) });

        var assigned = await users.AddToRoleAsync(user, roleName);
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            return BadRequest(new { message = string.Join(" ", assigned.Errors.Select(error => error.Description)) });
        }

        return Created($"/api/users/{user.Id}", new UserResponse(user.Id, user.DisplayName, user.Email!, [roleName]));
    }

    [HttpPut("{userId}")]
    [Authorize(Policy = Permissions.UsersUpdate)]
    public async Task<IActionResult> Update(string userId, [FromBody] UpdateUserRequest request)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return NotFound(new { message = "Usuario no encontrado." });

        var email = request.Email?.Trim() ?? "";
        var displayName = request.DisplayName?.Trim() ?? "";
        if (displayName.Length is < 2 or > 100 || !new EmailAddressAttribute().IsValid(email))
            return BadRequest(new { message = "Nombre o correo no válidos." });

        user.DisplayName = displayName;
        user.Email = email;
        user.UserName = email;
        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded)
            return BadRequest(new { message = string.Join(" ", updated.Errors.Select(error => error.Description)) });
        return Ok(new UserResponse(user.Id, user.DisplayName, email, (await users.GetRolesAsync(user)).ToArray()));
    }

    [HttpPut("{userId}/roles")]
    [Authorize(Policy = Permissions.UsersRolesManage)]
    public async Task<IActionResult> AssignRoles(string userId, [FromBody] AssignRolesRequest request)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return NotFound(new { message = "Usuario no encontrado." });
        var requestedRoles = request.Roles?.Select(role => role.Trim()).Where(role => role.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? [];
        if (requestedRoles.Length == 0) return BadRequest(new { message = "Asigna al menos un rol." });
        foreach (var roleName in requestedRoles)
            if (await roles.FindByNameAsync(roleName) is null)
                return BadRequest(new { message = $"El rol {roleName} no existe." });

        var currentRoles = await users.GetRolesAsync(user);
        if (currentRoles.Contains(SystemRoles.Admin, StringComparer.OrdinalIgnoreCase) &&
            !requestedRoles.Contains(SystemRoles.Admin, StringComparer.OrdinalIgnoreCase) &&
            (await users.GetUsersInRoleAsync(SystemRoles.Admin)).Count <= 1)
            return Conflict(new { message = "No se puede quitar el último administrador." });

        var callerId = User.FindFirst("sub")?.Value;
        if (callerId == user.Id && !requestedRoles.Intersect(currentRoles, StringComparer.OrdinalIgnoreCase).Any())
            return Conflict(new { message = "No puedes quitarte todos tus roles." });

        await using var transaction = await database.Database.BeginTransactionAsync();
        var removed = await users.RemoveFromRolesAsync(user, currentRoles.Except(requestedRoles, StringComparer.OrdinalIgnoreCase));
        if (!removed.Succeeded)
        {
            await transaction.RollbackAsync();
            return BadRequest(new { message = string.Join(" ", removed.Errors.Select(error => error.Description)) });
        }

        var added = await users.AddToRolesAsync(user, requestedRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase));
        if (!added.Succeeded)
        {
            await transaction.RollbackAsync();
            return BadRequest(new { message = string.Join(" ", added.Errors.Select(error => error.Description)) });
        }

        await transaction.CommitAsync();
        return Ok(new UserResponse(user.Id, user.DisplayName, user.Email ?? "", (await users.GetRolesAsync(user)).ToArray()));
    }

    [HttpDelete("{userId}")]
    [Authorize(Policy = Permissions.UsersDelete)]
    public async Task<IActionResult> Delete(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return NotFound(new { message = "Usuario no encontrado." });
        if (User.FindFirst("sub")?.Value == user.Id)
            return Conflict(new { message = "No puedes eliminar tu propia cuenta mientras tienes una sesión activa." });
        if (await users.IsInRoleAsync(user, SystemRoles.Admin) &&
            (await users.GetUsersInRoleAsync(SystemRoles.Admin)).Count <= 1)
            return Conflict(new { message = "No se puede eliminar el último administrador." });

        var deleted = await users.DeleteAsync(user);
        return deleted.Succeeded
            ? NoContent()
            : BadRequest(new { message = string.Join(" ", deleted.Errors.Select(error => error.Description)) });
    }
}
