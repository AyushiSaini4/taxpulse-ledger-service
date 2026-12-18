# TaxPulse Ledger Service

A portfolio-grade, production-shaped ASP.NET Core 8 Web API demonstrating
multi-jurisdiction tax rule evaluation, invoice ingestion, idempotent ledger
posting, and audit-trail export — built around Clean Architecture, CQRS, the
transactional outbox pattern, and double-entry ledger semantics.

> **Scope note:** this is a from-scratch, interview/portfolio-oriented build
> written and reviewed in a sandboxed environment without .NET SDK or network
> access (see "Build Verification" below). Every file is complete,
> intentionally-structured C#, but it has not been compiled by a `dotnet
> build` in this environment — run the steps below in your own machine or CI
> before treating it as verified. See "Known Limitations" for the specific
> spots most likely to need a tweak on first build.

## Architecture

```mermaid
flowchart LR
    subgraph Client
        C[Caller / Order System]
    end

    subgraph API["TaxPulse.Api"]
        EP[Minimal API Endpoints]
        MW[Correlation-ID · Security Headers · API-Key Auth]
        ERR[ProblemDetails Exception Handling]
    end

    subgraph APP["TaxPulse.Application"]
        CMD[PostInvoiceCommand + Handler]
        QRY[GetLedgerEntriesQuery + Handler]
        VAL[FluentValidation Pipeline Behavior]
    end

    subgraph DOM["TaxPulse.Domain"]
        INV[Invoice Aggregate]
        LED[LedgerEntry]
        RULE[TaxRuleEngine — split CGST/SGST/IGST, VAT, State/County/City]
        EVT[Domain Events]
    end

    subgraph INFRA["TaxPulse.Infrastructure"]
        EF[(EF Core DbContext)]
        OUTBOX[(outbox_messages)]
        IDEMP[(idempotency_records)]
        BUS[IMessageBus: InMemory / Azure Service Bus]
    end

    subgraph DB[(PostgreSQL / SQL Server)]
    end

    C -->|HTTPS + X-Api-Key| MW --> EP --> VAL --> CMD --> INV
    INV --> RULE
    INV --> LED
    INV --> EVT
    CMD --> EF
    EVT -.->|SaveChanges interceptor| OUTBOX
    CMD --> IDEMP
    EF --> DB
    OUTBOX -.->|background dispatcher, not yet implemented| BUS
    QRY --> EF
```

See [`docs/adr-001-outbox-idempotency.md`](docs/adr-001-outbox-idempotency.md)
for the reasoning behind the outbox + idempotency-key design.

## Solution layout

```
TaxPulseLedger.sln
src/
  TaxPulse.Domain/          entities, value objects, split-tax rule engine, Result/Error types
  TaxPulse.Application/     CQRS commands/queries, DTOs, FluentValidation validators, abstractions
  TaxPulse.Infrastructure/  EF Core DbContext, outbox interceptor, idempotency store, message bus
  TaxPulse.Api/             minimal APIs, auth, middleware, health checks, OpenAPI
tests/
  TaxPulse.UnitTests/       xUnit + FluentAssertions + Moq — tax calc, idempotency, validation, posting
deploy/
  Dockerfile, docker-compose.yml, k8s/ (Deployment, Service, HPA), infra-as-code-notes.md
docs/
  adr-001-outbox-idempotency.md, sample-payloads.md
.github/workflows/ci.yml  restore → build → test → CodeQL → Trivy image scan
```

## API contract

| Method | Path                                   | Purpose                                             | Auth      |
|--------|-----------------------------------------|------------------------------------------------------|-----------|
| POST   | `/api/v1/invoices`                      | Ingest + post an invoice (idempotent)                | API key   |
| GET    | `/api/v1/ledger/entries/by-invoice/{id}`| Posted ledger entries for one invoice                | API key   |
| GET    | `/api/v1/ledger/entries/export`         | Paged ledger export by date range                    | API key   |
| GET    | `/health/live`                          | Liveness (no dependency checks)                      | Anonymous |
| GET    | `/health/ready`                         | Readiness (DB connectivity)                          | Anonymous |

Full request/response examples: [`docs/sample-payloads.md`](docs/sample-payloads.md).
Interactive OpenAPI (Development only): `/swagger`.

## Local run

### Option A — Docker Compose (Postgres + API)
```bash
cd deploy
docker compose up --build
curl http://localhost:8080/health/ready
```

### Option B — `dotnet run` against a local Postgres
```bash
# 1. Start Postgres (or point Database:ConnectionString at an existing one)
docker run -d --name taxpulse-pg -e POSTGRES_PASSWORD=devpassword \
  -e POSTGRES_DB=taxpulse_dev -e POSTGRES_USER=taxpulse -p 5432:5432 postgres:16-alpine

# 2. Restore and run
dotnet restore
dotnet ef database update --project src/TaxPulse.Infrastructure --startup-project src/TaxPulse.Api
dotnet run --project src/TaxPulse.Api
```

### Running tests
```bash
dotnet test
```

## Build verification

This repository was authored in a sandboxed agent environment with **no
outbound access to `dot.net`, NuGet, or apt package mirrors** — the .NET SDK
could not be installed there, so `dotnet restore/build/test` has not been
run against this code. Please run `dotnet build TaxPulseLedger.sln` and
`dotnet test` as the first step after cloning, and treat any compiler error
as a small, local fix (most likely candidates listed below) rather than a
sign of a structural problem — the project/namespace/DI wiring has been
checked by hand, line by line, but hand-checking is not a substitute for the
compiler.

## Security & DevSecOps notes

- **Idempotency**: `Idempotency-Key`-equivalent field is required on
  `POST /invoices`; a unique DB index — not just an in-memory check —
  arbitrates concurrent duplicate requests (ADR-001).
- **Auth**: static API-key scheme (`X-Api-Key`) using a constant-time
  comparison. This is a *stub* appropriate for a pilot's service-to-service
  calls — see milestones below for the production path (JWT / mTLS).
- **Transport**: `UseHttpsRedirection` + HSTS outside Development; a
  locked-down `Content-Security-Policy: default-src 'none'` and the usual
  `X-Content-Type-Options` / `X-Frame-Options` / `Referrer-Policy` headers
  on every response.
- **Error handling**: all expected failures (validation, not-found,
  conflict) map to typed `Error` records → RFC 7807 `ProblemDetails`, never
  a raw exception message; unexpected exceptions are caught centrally
  (`GlobalExceptionHandler`) and logged with the request's correlation ID,
  never echoed to the caller.
- **Correlation IDs**: every request gets an `X-Correlation-Id` (inbound
  value honored if present), echoed on the response and attached to the log
  scope — the thread you pull on when a client reports an issue.
- **Container**: multi-stage Dockerfile, non-root user, read-only root
  filesystem in the k8s manifest, dropped Linux capabilities.
- **CI**: `ci.yml` runs restore/build/test, then CodeQL static analysis, then
  a Trivy scan of the built container image (fails the build on
  CRITICAL/HIGH CVEs), with SARIF uploaded to the GitHub Security tab.
- **Secrets**: no secret ever lives in `appsettings*.json` checked into this
  repo beyond placeholder/dev-only values — production wiring is via k8s
  `Secret` objects (see `deploy/k8s/deployment.yaml`), ideally backed by Key
  Vault + Workload Identity (see `deploy/infra-as-code-notes.md`).

## Planned Post-Submission Milestones

- [ ] Run `dotnet ef migrations add InitialCreate` and commit the generated
      migration (the `Migrations/` folder currently only holds a placeholder
      — no migration has been generated, since that requires the SDK).
- [ ] Add `WebApplicationFactory`-based integration tests exercising the
      real HTTP pipeline + a Testcontainers Postgres instance (the
      `public partial class Program` marker in `Program.cs` is already in
      place for this).
- [ ] Implement the background outbox dispatcher (poll
      `outbox_messages WHERE processed_at_utc IS NULL`, call `IMessageBus`,
      mark processed) — referenced throughout ADR-001 but intentionally
      left as a documented gap rather than an untested hosted service.
- [ ] Verify AKS deployment end-to-end: build the image in CI, push to ACR,
      apply the `deploy/k8s/*.yaml` manifests against a real cluster, and
      confirm the readiness/liveness probes and HPA behave as configured.
- [ ] Write the actual Bicep/Terraform modules sketched in
      `deploy/infra-as-code-notes.md`.
- [ ] Move API-key auth to JWT (or mTLS for service-to-service) and move the
      `IIdempotencyStore`/outbox retention to a scheduled cleanup job.
- [ ] Load-test the `POST /invoices` idempotency-reservation round trip to
      confirm the extra synchronous write doesn't become a bottleneck at
      expected volume.

## Known limitations (read before your first build)

- **EF Core query translation of value-object equality** (`Invoice.IdempotencyKey == keyResult.Value`
  in `InvoiceRepository`, `Jurisdiction.Code == codeResult.Value` in
  `JurisdictionRepository`) relies on EF Core 8 translating equality over a
  `HasConversion`-mapped property through the converter. This is a
  well-established pattern but has not been executed against a real
  provider here — if it doesn't translate cleanly on your EF Core patch
  version, the fix is to compare the underlying `.Value` string instead and
  adjust the conversion lookup accordingly.
- **Backing-field collection navigations** (`Invoice._lines`,
  `Invoice._ledgerEntries`, `Jurisdiction._rules`) are configured via
  `HasMany("_fieldName")` + `UsePropertyAccessMode(PropertyAccessMode.Field)`
  to keep the aggregates' public API read-only (`IReadOnlyCollection<T>`).
  This is standard EF Core practice but is also exactly the kind of thing
  worth confirming with `dotnet ef migrations add` before trusting it.
- **No migration has been generated** — see the milestones checklist above.
- **The Azure Service Bus publisher is a structurally-complete stub**: it
  has never been run against a real or emulated Service Bus namespace.
- **`appsettings.json`/`appsettings.Development.json`** contain placeholder
  connection strings and an obviously-fake dev API key — replace both
  before deploying anywhere real, and never commit the production values.

## License

Portfolio project — no license file included; treat as "all rights
reserved" unless the repository owner adds one.
