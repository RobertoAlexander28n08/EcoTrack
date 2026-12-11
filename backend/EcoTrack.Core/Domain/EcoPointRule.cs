namespace EcoTrack.Core.Domain;

public sealed class EcoPointRule
{
    public int Id { get; private set; }
    public int CollectionMaterialRuleId { get; private set; }
    public CollectionMaterialRule MaterialRule { get; private set; } = null!;
    public decimal PointsPerKg { get; private set; }
    public decimal? BonusThresholdKg { get; private set; }
    public int BonusPoints { get; private set; }
    public bool IsActive { get; private set; }

    private EcoPointRule() { }

    public static EcoPointRule Create(
        int collectionMaterialRuleId,
        decimal pointsPerKg,
        decimal? bonusThresholdKg,
        int bonusPoints,
        bool isActive = true)
    {
        if (collectionMaterialRuleId <= 0)
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "Selecciona un material válido para la regla de puntos.");
        if (pointsPerKg is < 0m or > 1000m)
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "Los puntos por kg deben estar entre 0 y 1000.");
        if (bonusThresholdKg is { } threshold && (threshold < 0.1m || threshold > 1000m))
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "El umbral del bono debe estar entre 0,1 y 1000 kg.");
        if (bonusPoints is < 0 or > 100000 || (bonusThresholdKg is null && bonusPoints > 0))
            throw new DomainRuleException(
                DomainRuleErrorKind.Invalid,
                "El bono debe estar entre 0 y 100000 puntos y requiere un umbral de kg.");

        return new EcoPointRule
        {
            CollectionMaterialRuleId = collectionMaterialRuleId,
            PointsPerKg = pointsPerKg,
            BonusThresholdKg = bonusThresholdKg,
            BonusPoints = bonusPoints,
            IsActive = isActive
        };
    }

    public int CalculatePoints(decimal quantityKg)
    {
        if (quantityKg is < 0m or > 1000m)
            throw new DomainRuleException(
                DomainRuleErrorKind.Invalid,
                "La cantidad debe estar entre 0 y 1000 kg al calcular puntos.");
        if (!IsActive) return 0;

        var points = decimal.Round(quantityKg * PointsPerKg, 0, MidpointRounding.AwayFromZero);
        if (BonusThresholdKg is { } threshold && quantityKg >= threshold)
            points += BonusPoints;

        return decimal.ToInt32(points);
    }

    public void Update(decimal pointsPerKg, decimal? bonusThresholdKg, int bonusPoints, bool isActive)
    {
        var updated = Create(CollectionMaterialRuleId, pointsPerKg, bonusThresholdKg, bonusPoints, isActive);
        PointsPerKg = updated.PointsPerKg;
        BonusThresholdKg = updated.BonusThresholdKg;
        BonusPoints = updated.BonusPoints;
        IsActive = updated.IsActive;
    }
}
