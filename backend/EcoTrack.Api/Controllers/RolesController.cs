using System.Security.Claims;
using EcoTrack.Api.Contracts;
using EcoTrack.Api.Models;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize]
public sealed class RolesController(RoleManager<ApplicationRole> roles, UserManager<ApplicationUser> users) : ControllerBase
{
    [HttpGet("permissions")]
    [Authorize(Policy = Permissions.RolesRead)]
    public IActionResult GetPermissions() => Ok(new { permissions = Permissions.All });

    [HttpGet]
    [Authorize(Policy = Permissions.RolesRead)]
    public async Task<IActionResult> GetAll()
    {
        var allRoles = await roles.Roles.OrderBy(role => role.Name).ToListAsync();
        var response = new List<RoleResponse>(allRoles.Count);
        foreach (var role in allRoles)
        {
            var claims = await roles.GetClaimsAsync(role);
            var assignedUsers = await users.GetUsersInRoleAsync(role.Name!);
            response.Add(new RoleResponse(role.Id, role.Name ?? "",
                claims.Where(claim => claim.Type == "permission").Select(claim => claim.Value).Order().ToArray(),
                assignedUsers.Count));
        }
        return Ok(response);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.RolesCreate)]
    public async Task<IActionResult> Create([FromBody] CreateRoleRequest request)
    {
        var name = request.Name?.Trim() ?? "";
        var permissions = request.Permissions?.Distinct(StringComparer.Ordinal).ToArray() ?? [];
        if (name.Length is < 2 or > 32)
            return BadRequest(new { message = "El nombre del rol debe tener entre 2 y 32 caracteres." });
        if (permissions.Any(permission => !Permissions.IsKnown(permission)))
            return BadRequest(new { message = "La solicitud incluye permisos desconocidos." });

        var role = new ApplicationRole(name);
        var created = await roles.CreateAsync(role);
        if (!created.Succeeded)
            return BadRequest(new { message = string.Join(" ", created.Errors.Select(error => error.Description)) });

        foreach (var permission in permissions)
        {
            var added = await roles.AddClaimAsync(role, new Claim("permission", permission));
            if (added.Succeeded) continue;
            await roles.DeleteAsync(role);
            return BadRequest(new { message = string.Join(" ", added.Errors.Select(error => error.Description)) });
        }

        return Created($"/api/roles/{role.Id}", new RoleResponse(role.Id, name, permissions, 0));
    }

    [HttpPut("{roleId}")]
    [Authorize(Policy = Permissions.RolesUpdate)]
    public async Task<IActionResult> Rename(string roleId, [FromBody] RenameRoleRequest request)
    {
        var role = await roles.FindByIdAsync(roleId);
        if (role is null) return NotFound(new { message = "Rol no encontrado." });
        if (SystemRoles.IsBuiltIn(role.Name))
            return Conflict(new { message = "Los roles base no se pueden renombrar." });
        var newName = request.Name?.Trim() ?? "";
        if (newName.Length is < 2 or > 32)
            return BadRequest(new { message = "El nombre del rol debe tener entre 2 y 32 caracteres." });
        var existing = await roles.FindByNameAsync(newName);
        if (existing is not null && existing.Id != role.Id)
            return Conflict(new { message = "Ya existe un rol con ese nombre." });

        role.Name = newName;
        var updated = await roles.UpdateAsync(role);
        return updated.Succeeded
            ? Ok(new { role.Id, role.Name })
            : BadRequest(new { message = string.Join(" ", updated.Errors.Select(error => error.Description)) });
    }

    [HttpPut("{roleId}/permissions")]
    [Authorize(Policy = Permissions.RolesPermissionsManage)]
    public async Task<IActionResult> UpdatePermissions(string roleId, [FromBody] UpdateRolePermissionsRequest request)
    {
        var role = await roles.FindByIdAsync(roleId);
        if (role is null) return NotFound(new { message = "Rol no encontrado." });
        if (SystemRoles.IsBuiltIn(role.Name))
            return Conflict(new { message = "Los permisos de los roles base están protegidos." });
        var permissions = request.Permissions?.Distinct(StringComparer.Ordinal).ToArray() ?? [];
        if (permissions.Any(permission => !Permissions.IsKnown(permission)))
            return BadRequest(new { message = "La solicitud incluye permisos desconocidos." });

        var existingClaims = (await roles.GetClaimsAsync(role)).Where(claim => claim.Type == "permission").ToArray();
        foreach (var claim in existingClaims)
        {
            var removed = await roles.RemoveClaimAsync(role, claim);
            if (!removed.Succeeded) return Problem("No se pudieron reemplazar los permisos del rol.", statusCode: 500);
        }
        foreach (var permission in permissions)
        {
            var added = await roles.AddClaimAsync(role, new Claim("permission", permission));
            if (!added.Succeeded) return Problem("No se pudieron guardar todos los permisos del rol.", statusCode: 500);
        }

        return Ok(new { role.Id, role.Name, permissions });
    }

    [HttpDelete("{roleId}")]
    [Authorize(Policy = Permissions.RolesDelete)]
    public async Task<IActionResult> Delete(string roleId)
    {
        var role = await roles.FindByIdAsync(roleId);
        if (role is null) return NotFound(new { message = "Rol no encontrado." });
        if (SystemRoles.IsBuiltIn(role.Name))
            return Conflict(new { message = "Los roles base no se pueden eliminar." });
        if ((await users.GetUsersInRoleAsync(role.Name!)).Count > 0)
            return Conflict(new { message = "Quita el rol de todos los usuarios antes de eliminarlo." });

        var deleted = await roles.DeleteAsync(role);
        return deleted.Succeeded
            ? NoContent()
            : BadRequest(new { message = string.Join(" ", deleted.Errors.Select(error => error.Description)) });
    }
}
