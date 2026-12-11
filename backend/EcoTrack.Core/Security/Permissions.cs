namespace EcoTrack.Core.Security;

public static class Permissions
{
    public const string UsersRead = "users.read";
    public const string UsersCreate = "users.create";
    public const string UsersUpdate = "users.update";
    public const string UsersRolesManage = "users.roles.manage";
    public const string UsersDelete = "users.delete";
    public const string RolesRead = "roles.read";
    public const string RolesCreate = "roles.create";
    public const string RolesUpdate = "roles.update";
    public const string RolesDelete = "roles.delete";
    public const string RolesPermissionsManage = "roles.permissions.manage";
    public const string RequestsRead = "requests.read";
    public const string RequestsReadAll = "requests.read.all";
    public const string RequestsCreate = "requests.create";
    public const string RequestsStatusUpdate = "requests.status.update";
    public const string RequestsDelete = "requests.delete";
    public const string CollectionRulesManage = "collection-rules.manage";
    public const string RoutesRead = "routes.read";
    public const string RoutesManage = "routes.manage";

    public static readonly string[] All =
    [
        UsersRead, UsersCreate, UsersUpdate, UsersRolesManage, UsersDelete,
        RolesRead, RolesCreate, RolesUpdate, RolesDelete, RolesPermissionsManage,
        RequestsRead, RequestsReadAll, RequestsCreate, RequestsStatusUpdate, RequestsDelete,
        CollectionRulesManage,
        RoutesRead, RoutesManage
    ];

    public static readonly string[] Admin = [.. All];
    public static readonly string[] Vecino = [RequestsRead, RequestsCreate];
    public static readonly string[] Reciclador =
    [
        RequestsRead, RequestsReadAll, RequestsStatusUpdate,
        RoutesRead, RoutesManage
    ];

    public static bool IsKnown(string? permission) =>
        permission is not null && All.Contains(permission, StringComparer.Ordinal);
}

public static class SystemRoles
{
    private static readonly HashSet<string> BuiltIn = new(StringComparer.OrdinalIgnoreCase)
    {
        Admin, Vecino, Reciclador
    };

    public const string Admin = "Admin";
    public const string Vecino = "Vecino";
    public const string Reciclador = "Reciclador";

    public static bool IsBuiltIn(string? roleName) => roleName is not null && BuiltIn.Contains(roleName);
}
