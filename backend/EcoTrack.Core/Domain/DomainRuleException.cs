using System;

namespace EcoTrack.Core.Domain;

public enum DomainRuleErrorKind
{
    Invalid,
    Conflict,
    NotFound
}

public sealed class DomainRuleException(DomainRuleErrorKind kind, string message) : Exception(message)
{
    public DomainRuleErrorKind Kind { get; } = kind;
}
