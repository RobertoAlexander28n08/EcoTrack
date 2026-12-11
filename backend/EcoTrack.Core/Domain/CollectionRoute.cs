namespace EcoTrack.Core.Domain;

public sealed class CollectionRoute
{
    private readonly List<RouteStop> _stops = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? FinishedAtUtc { get; private set; }
    public IReadOnlyCollection<RouteStop> Stops => _stops.AsReadOnly();

    private CollectionRoute() { }

    public CollectionRoute(string name, IEnumerable<RouteStop> stops)
    {
        var normalizedName = name?.Trim() ?? "";
        if (normalizedName.Length is 0 or > 100)
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "El nombre de la ruta debe tener entre 1 y 100 caracteres.");
        ArgumentNullException.ThrowIfNull(stops);

        Name = normalizedName;
        _stops.AddRange(stops);
    }

    public void Start(DateTime startedAtUtc)
    {
        if (StartedAtUtc is not null || FinishedAtUtc is not null)
            throw new DomainRuleException(DomainRuleErrorKind.Conflict, "La ruta ya fue iniciada o finalizada.");

        StartedAtUtc = startedAtUtc;
    }

    public void CompleteStop(Guid stopId, DateTime completedAtUtc)
    {
        if (StartedAtUtc is null || FinishedAtUtc is not null)
            throw new DomainRuleException(DomainRuleErrorKind.Conflict, "La ruta debe estar iniciada y sin finalizar.");
        var stop = Stops.FirstOrDefault(item => item.Id == stopId);
        if (stop is null)
            throw new DomainRuleException(DomainRuleErrorKind.NotFound, "Parada no encontrada.");
        if (stop.CompletedAtUtc is not null)
            throw new DomainRuleException(DomainRuleErrorKind.Conflict, "La parada ya fue registrada.");

        stop.MarkCompleted(completedAtUtc);
    }

    public void Finish(DateTime finishedAtUtc)
    {
        if (StartedAtUtc is null || FinishedAtUtc is not null)
            throw new DomainRuleException(DomainRuleErrorKind.Conflict, "La ruta debe estar iniciada y sin finalizar.");
        if (Stops.Count == 0 || Stops.Any(stop => stop.CompletedAtUtc is null))
            throw new DomainRuleException(DomainRuleErrorKind.Conflict, "Registra todas las paradas antes de finalizar.");

        FinishedAtUtc = finishedAtUtc;
    }
}

public sealed class RouteStop
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid RouteId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public DateTime? CompletedAtUtc { get; private set; }

    private RouteStop() { }

    public RouteStop(string name, string address)
    {
        var normalizedName = name?.Trim() ?? "";
        var normalizedAddress = address?.Trim() ?? "";
        if (normalizedName.Length is 0 or > 100 || normalizedAddress.Length is 0 or > 160)
            throw new DomainRuleException(DomainRuleErrorKind.Invalid, "El nombre o la dirección de la parada no respeta la longitud permitida.");

        Name = normalizedName;
        Address = normalizedAddress;
    }

    internal void MarkCompleted(DateTime completedAtUtc) => CompletedAtUtc = completedAtUtc;
}
