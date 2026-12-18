using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaxPulse.Application.Abstractions;

namespace TaxPulse.Infrastructure.Messaging;

/// <summary>
/// Production-ready-shaped Azure Service Bus publisher stub. The client and
/// sender are created lazily and cached for the process lifetime; wire this
/// up behind Messaging:Provider = "AzureServiceBus" once a namespace and
/// connection string (ideally via managed identity, not a shared access key)
/// are available. Not covered by unit tests — integration-test this against
/// a real or emulated namespace before relying on it (see README "Planned
/// Post-Submission Milestones").
/// </summary>
public sealed class AzureServiceBusMessageBus : IMessageBus, IAsyncDisposable
{
    private readonly MessagingOptions _options;
    private readonly ILogger<AzureServiceBusMessageBus> _logger;
    private readonly Lazy<ServiceBusClient> _client;
    private ServiceBusSender? _sender;

    public AzureServiceBusMessageBus(IOptions<MessagingOptions> options, ILogger<AzureServiceBusMessageBus> logger)
    {
        _options = options.Value;
        _logger = logger;
        _client = new Lazy<ServiceBusClient>(() =>
        {
            if (string.IsNullOrWhiteSpace(_options.ServiceBusConnectionString))
                throw new InvalidOperationException("Messaging:ServiceBusConnectionString must be set when Messaging:Provider is AzureServiceBus.");

            return new ServiceBusClient(_options.ServiceBusConnectionString);
        });
    }

    public async Task PublishAsync(string messageType, string payloadJson, CancellationToken cancellationToken = default)
    {
        _sender ??= _client.Value.CreateSender(_options.TopicName);

        var message = new ServiceBusMessage(payloadJson)
        {
            Subject = messageType,
            ContentType = "application/json",
            MessageId = Guid.NewGuid().ToString()
        };

        try
        {
            await _sender.SendMessageAsync(message, cancellationToken);
        }
        catch (ServiceBusException ex)
        {
            _logger.LogError(ex, "Failed to publish {MessageType} to Service Bus topic {Topic}.", messageType, _options.TopicName);
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_sender is not null) await _sender.DisposeAsync();
        if (_client.IsValueCreated) await _client.Value.DisposeAsync();
    }
}
