namespace TaxPulse.Application.Abstractions;

/// <summary>Abstraction over "now" so tax-effective-date logic is deterministically testable.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
