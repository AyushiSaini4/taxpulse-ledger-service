using Microsoft.Extensions.Logging;
using TaxPulse.Application.Abstractions;

namespace TaxPulse.Infrastructure.Messaging;

/// <summary>
/// Default local/dev transport: logs the message rather than calling an
/// external broker. Used when Messaging:Provider = "InMemory" in config.
/// Swap for AzureServiceBusMessageBus in any environment that needs real
/// cross-service delivery.
/// </summary>
public sealed class InMemoryMessageBus : IMessageBus
{
    private readonly ILogger<InMemoryMessageBus> _logger;

    public InMemoryMessageBus(ILogger<InMemoryMessageBus> logger) => _logger = logger;

    public Task PublishAsync(string messageType, string payloadJson, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("In-memory bus publish {MessageType}: {PayloadJson}", messageType, payloadJson);
        return Task.CompletedTask;
    }
}
