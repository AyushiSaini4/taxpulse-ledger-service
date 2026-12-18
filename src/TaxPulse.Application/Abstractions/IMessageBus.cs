namespace TaxPulse.Application.Abstractions;

/// <summary>
/// Publishes an already-persisted outbox message to the external transport.
/// A background dispatcher (not request-scoped) polls undispatched outbox
/// rows and calls this after the originating transaction has committed —
/// this decouples "ledger entry exists" from "downstream systems notified",
/// which is what makes the write path safe even if the bus is down.
/// </summary>
public interface IMessageBus
{
    Task PublishAsync(string messageType, string payloadJson, CancellationToken cancellationToken = default);
}
