namespace EcoTrack.Api.Contracts;

public sealed record LoginRequest(string? Email, string? Password);
public sealed record CreateUserRequest(string DisplayName, string Email, string Password, string Role);
public sealed record UpdateUserRequest(string DisplayName, string Email);
public sealed record AssignRolesRequest(string[] Roles);
public sealed record CreateRoleRequest(string Name, string[] Permissions);
public sealed record RenameRoleRequest(string Name);
public sealed record UpdateRolePermissionsRequest(string[] Permissions);
public sealed record CreateCollectionRequest(
    string Material,
    decimal Quantity,
    string? Address,
    string? Description,
    double? Latitude,
    double? Longitude);
public sealed record CreateCollectionRuleRequest(
    string? Material,
    decimal MinimumQuantityKg,
    decimal MaximumQuantityKg,
    string? PreparationInstructions);
public sealed record UpdateCollectionRuleRequest(
    string? Material,
    decimal MinimumQuantityKg,
    decimal MaximumQuantityKg,
    string? PreparationInstructions,
    bool IsActive);
public sealed record UpdateEcoPointRuleRequest(
    decimal PointsPerKg,
    decimal? BonusThresholdKg,
    int BonusPoints,
    bool IsActive);
public sealed record UpdateCollectionStatusRequest(string Status);

public sealed record UserResponse(string Id, string DisplayName, string Email, IReadOnlyList<string> Roles);
public sealed record RoleResponse(string Id, string Name, IReadOnlyList<string> Permissions, int AssignedUsers);
public sealed record CollectionRequestResponse(
    Guid Id,
    string UserId,
    string Material,
    decimal Quantity,
    string Address,
    double? Latitude,
    double? Longitude,
    string? Description,
    string Status,
    int EcoPointsAwarded,
    DateTime CreatedAtUtc);
public sealed record CollectionRuleResponse(
    int Id,
    string Material,
    decimal MinimumQuantityKg,
    decimal MaximumQuantityKg,
    string PreparationInstructions,
    bool IsActive);
public sealed record EcoPointRuleResponse(
    int Id,
    int CollectionMaterialRuleId,
    string Material,
    decimal PointsPerKg,
    decimal? BonusThresholdKg,
    int BonusPoints,
    bool IsActive);
public sealed record CollectionMaterialReportResponse(
    string Material,
    bool IsActive,
    decimal MinimumQuantityKg,
    decimal MaximumQuantityKg,
    decimal PointsPerKg,
    decimal? BonusThresholdKg,
    int BonusPoints,
    int CompletedRequestCount,
    double TotalQuantityKg,
    int TotalEcoPoints);
public sealed record RouteStopResponse(Guid Id, string Name, string Address, bool Done);
public sealed record CollectionRouteResponse(
    Guid Id,
    string Name,
    bool Started,
    bool Finished,
    IReadOnlyList<RouteStopResponse> Stops);
