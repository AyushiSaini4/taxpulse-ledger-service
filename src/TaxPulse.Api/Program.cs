using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi.Models;
using TaxPulse.Api.Auth;
using TaxPulse.Api.Endpoints;
using TaxPulse.Api.ErrorHandling;
using TaxPulse.Api.HealthChecks;
using TaxPulse.Api.Middleware;
using TaxPulse.Application;
using TaxPulse.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---------- Layer registration ----------
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ---------- Auth ----------
builder.Services
    .AddAuthentication(ApiKeyAuthenticationOptions.SchemeName)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        ApiKeyAuthenticationOptions.SchemeName,
        options => options.ValidApiKeys = builder.Configuration.GetSection("Auth:ApiKeys").Get<string[]>() ?? Array.Empty<string>());

builder.Services.AddAuthorization();

// ---------- Health checks ----------
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });

// ---------- Exception handling / ProblemDetails ----------
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// ---------- OpenAPI ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TaxPulse Ledger Service",
        Version = "v1",
        Description = "Multi-jurisdiction tax rule evaluation, invoice ingestion, and idempotent ledger posting."
    });

    options.AddSecurityDefinition(ApiKeyAuthenticationOptions.SchemeName, new OpenApiSecurityScheme
    {
        Name = ApiKeyAuthenticationOptions.HeaderName,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "API key required. Example: X-Api-Key: {your-key}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = ApiKeyAuthenticationOptions.SchemeName }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ---------- Middleware pipeline ----------
app.UseExceptionHandler(); // delegates to the registered IExceptionHandler (GlobalExceptionHandler)
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "TaxPulse Ledger Service v1");
    });
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapInvoiceEndpoints();
app.MapLedgerEndpoints();
app.MapHealthEndpoints();

app.Run();

// Exposed for WebApplicationFactory<Program>-based integration tests
// (none are included yet — see README "Planned Post-Submission Milestones").
public partial class Program
{
}
