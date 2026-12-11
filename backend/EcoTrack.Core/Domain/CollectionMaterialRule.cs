namespace EcoTrack.Core.Domain;

public sealed class CollectionMaterialRule
{
    public int Id { get; private set; }
    public string Material { get; private set; } = string.Empty;
    public decimal MinimumQuantityKg { get; private set; }
    public decimal MaximumQuantityKg { get; private set; }
    public string PreparationInstructions { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    private CollectionMaterialRule() { }

    public static CollectionMaterialRule Create(
        string? material,
        decimal minimumQuantityKg,
        decimal maximumQuantityKg,
        string? preparationInstructions,
        bool isActive = true)
    {
        var normalizedMaterial = material?.Trim() ?? "";
        var normalizedInstructions = preparationInstructions?.Trim() ?? "";

        if (normalizedMaterial.Length is < 2 or > 40)
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "El material debe tener entre 2 y 40 caracteres.");
        if (minimumQuantityKg is < 0.1m or > 1000m ||
            maximumQuantityKg is < 0.1m or > 1000m ||
            minimumQuantityKg > maximumQuantityKg)
            throw new DomainRuleException(
                DomainRuleErrorKind.Invalid,
                "El rango de cantidad debe estar entre 0,1 y 1000 kg y el mínimo no puede superar al máximo.");
        if (normalizedInstructions.Length > 240)
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "Las instrucciones no pueden superar 240 caracteres.");

        return new CollectionMaterialRule
        {
            Material = normalizedMaterial,
            MinimumQuantityKg = minimumQuantityKg,
            MaximumQuantityKg = maximumQuantityKg,
            PreparationInstructions = normalizedInstructions,
            IsActive = isActive
        };
    }

    public void Update(
        string? material,
        decimal minimumQuantityKg,
        decimal maximumQuantityKg,
        string? preparationInstructions,
        bool isActive)
    {
        var updated = Create(material, minimumQuantityKg, maximumQuantityKg, preparationInstructions, isActive);
        Material = updated.Material;
        MinimumQuantityKg = updated.MinimumQuantityKg;
        MaximumQuantityKg = updated.MaximumQuantityKg;
        PreparationInstructions = updated.PreparationInstructions;
        IsActive = updated.IsActive;
    }
}
