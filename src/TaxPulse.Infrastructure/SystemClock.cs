using TaxPulse.Application.Abstractions;

namespace TaxPulse.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
