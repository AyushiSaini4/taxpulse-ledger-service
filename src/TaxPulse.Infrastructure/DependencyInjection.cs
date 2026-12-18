using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaxPulse.Application.Abstractions;
using TaxPulse.Infrastructure.Idempotency;
using TaxPulse.Infrastructure.Messaging;
using TaxPulse.Infrastructure.Outbox;
using TaxPulse.Infrastructure.Persistence;
using TaxPulse.Infrastructure.Persistence.Interceptors;
using TaxPulse.Infrastructure.Persistence.Repositories;

namespace TaxPulse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<AuditSaveChangesInterceptor>();

        services.AddDbContext<TaxPulseDbContext>((provider, options) =>
        {
            var interceptor = provider.GetRequiredService<AuditSaveChangesInterceptor>();
            var databaseOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();

            switch (databaseOptions.Provider)
            {
                case DatabaseProvider.Postgres:
                    options.UseNpgsql(databaseOptions.ConnectionString);
                    break;
                case DatabaseProvider.SqlServer:
                default:
                    options.UseSqlServer(databaseOptions.ConnectionString);
                    break;
            }

            options.AddInterceptors(interceptor);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IJurisdictionRepository, JurisdictionRepository>();
        services.AddScoped<ILedgerReadStore, LedgerReadStore>();
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
        services.AddScoped<IOutboxWriter, EfOutboxWriter>();
        services.AddSingleton<IClock, SystemClock>();

        services.Configure<MessagingOptions>(configuration.GetSection(MessagingOptions.SectionName));
        var messagingOptions = configuration.GetSection(MessagingOptions.SectionName).Get<MessagingOptions>() ?? new MessagingOptions();

        if (string.Equals(messagingOptions.Provider, "AzureServiceBus", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IMessageBus, AzureServiceBusMessageBus>();
        else
            services.AddSingleton<IMessageBus, InMemoryMessageBus>();

        return services;
    }
}

public enum DatabaseProvider
{
    SqlServer = 0,
    Postgres = 1
}

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Postgres;
    public string ConnectionString { get; set; } = string.Empty;
}
