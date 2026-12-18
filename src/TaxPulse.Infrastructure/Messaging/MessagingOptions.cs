namespace TaxPulse.Infrastructure.Messaging;

public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    /// <summary>"InMemory" or "AzureServiceBus".</summary>
    public string Provider { get; set; } = "InMemory";

    /// <summary>Required when Provider = "AzureServiceBus". Prefer a managed-identity
    /// connection string / Key Vault reference over a plaintext secret in production.</summary>
    public string? ServiceBusConnectionString { get; set; }

    public string TopicName { get; set; } = "taxpulse-ledger-events";
}
