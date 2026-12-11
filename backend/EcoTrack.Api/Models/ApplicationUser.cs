using Microsoft.AspNetCore.Identity;

namespace EcoTrack.Api.Models;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class ApplicationRole : IdentityRole
{
    public ApplicationRole() { }

    public ApplicationRole(string name) : base(name) { }
}
