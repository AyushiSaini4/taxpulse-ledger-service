using Microsoft.AspNetCore.Authentication;

namespace TaxPulse.Api.Auth;

public sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string SchemeName = "ApiKey";
    public const string HeaderName = "X-Api-Key";

    /// <summary>
    /// Valid keys, bound from configuration (Auth:ApiKeys). This is a stub
    /// suitable for service-to-service calls during the pilot; production
    /// should move to per-client keys stored hashed in the database (or JWT
    /// issued by an identity provider — see README "Planned Post-Submission
    /// Milestones").
    /// </summary>
    public IReadOnlyCollection<string> ValidApiKeys { get; set; } = Array.Empty<string>();
}
