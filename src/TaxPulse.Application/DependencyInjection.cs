using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TaxPulse.Application.Common;
using TaxPulse.Domain.Rules;

namespace TaxPulse.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddSingleton<ITaxRuleEngine, TaxRuleEngine>();

        return services;
    }
}
