# syntax=docker/dockerfile:1

# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src

# Copy only the .csproj files first so `dotnet restore` is cached
# independently of source-code changes (faster incremental builds in CI).
COPY src/TaxPulse.Domain/TaxPulse.Domain.csproj src/TaxPulse.Domain/
COPY src/TaxPulse.Application/TaxPulse.Application.csproj src/TaxPulse.Application/
COPY src/TaxPulse.Infrastructure/TaxPulse.Infrastructure.csproj src/TaxPulse.Infrastructure/
COPY src/TaxPulse.Api/TaxPulse.Api.csproj src/TaxPulse.Api/
RUN dotnet restore src/TaxPulse.Api/TaxPulse.Api.csproj

COPY src/ src/
RUN dotnet publish src/TaxPulse.Api/TaxPulse.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime
WORKDIR /app

# Run as a non-root user — the base image ships a built-in "app" user (UID 64198)
# for exactly this purpose from the 8.0 alpine images onward.
RUN addgroup -S taxpulse && adduser -S taxpulse -G taxpulse
USER taxpulse

COPY --from=build --chown=taxpulse:taxpulse /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0

EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=3s --start-period=20s --retries=3 \
    CMD wget --quiet --tries=1 --spider http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "TaxPulse.Api.dll"]
