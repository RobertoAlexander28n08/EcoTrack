namespace EcoTrack.Core.Domain;

public sealed class CollectionRequest
{
    private const double MinLatitude = -0.45;
    private const double MaxLatitude = -0.04;
    private const double MinLongitude = -78.65;
    private const double MaxLongitude = -78.30;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string UserId { get; private set; } = string.Empty;
    public string Material { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public string Address { get; private set; } = string.Empty;
    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }
    public string? Description { get; private set; }
    public string Status { get; private set; } = "Programada";
    public int EcoPointsAwarded { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    private CollectionRequest() { }

    public static CollectionRequest Create(
        string? userId,
        string? material,
        decimal quantity,
        string? address,
        string? description,
        double? latitude,
        double? longitude,
        CollectionMaterialRule? materialRule)
    {
        var normalizedMaterial = material?.Trim() ?? "";
        var normalizedAddress = address?.Trim() ?? "";
        var normalizedDescription = description?.Trim();

        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "La solicitud debe pertenecer a un usuario válido.");
        if (materialRule is null || !materialRule.IsActive ||
            !string.Equals(normalizedMaterial, materialRule.Material, StringComparison.Ordinal))
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "Selecciona un material habilitado para recolección.");
        if (quantity < materialRule.MinimumQuantityKg || quantity > materialRule.MaximumQuantityKg)
            throw new DomainRuleException(
                DomainRuleErrorKind.Invalid,
                $"La cantidad de {materialRule.Material} debe estar entre {materialRule.MinimumQuantityKg:0.##} y {materialRule.MaximumQuantityKg:0.##} kg.");
        if (normalizedAddress.Length > 120 || normalizedDescription?.Length > 240)
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "La dirección o descripción no respeta la longitud permitida.");
        if (latitude is not { } lat || longitude is not { } lon ||
            !double.IsFinite(lat) || !double.IsFinite(lon) ||
            lat < MinLatitude || lat > MaxLatitude || lon < MinLongitude || lon > MaxLongitude)
            throw new DomainRuleException(
                DomainRuleErrorKind.Invalid,
                "Selecciona un punto dentro del área aproximada de Quito en el mapa.");

        return new CollectionRequest
        {
            UserId = userId,
            Material = normalizedMaterial,
            Quantity = quantity,
            Address = normalizedAddress,
            Latitude = lat,
            Longitude = lon,
            Description = string.IsNullOrWhiteSpace(normalizedDescription) ? null : normalizedDescription
        };
    }

    public void AdvanceTo(string? nextStatus, int? ecoPointsAwarded = null)
    {
        var normalizedStatus = nextStatus?.Trim() ?? "";
        var canAdvance = (Status, normalizedStatus) is ("Programada", "En camino") or ("En camino", "Completada");
        if (!canAdvance)
            throw new DomainRuleException(
                DomainRuleErrorKind.Conflict,
                "La solicitud solo puede avanzar de Programada a En camino y luego a Completada.");

        if (normalizedStatus == "Completada")
        {
            if (ecoPointsAwarded is null or < 0)
                throw new DomainRuleException(
                    DomainRuleErrorKind.Invalid,
                    "Calcula puntos ecológicos válidos antes de completar la solicitud.");
            EcoPointsAwarded = ecoPointsAwarded.Value;
        }

        Status = normalizedStatus;
    }
}
