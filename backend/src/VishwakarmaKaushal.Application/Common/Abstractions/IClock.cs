namespace VishwakarmaKaushal.Application.Common.Abstractions;

/// <summary>Current time. Injected so business rules stay deterministic and testable.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
