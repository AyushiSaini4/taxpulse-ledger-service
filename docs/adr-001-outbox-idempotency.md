# ADR-001: Transactional Outbox + Idempotency Keys for Ledger Posting

**Status:** Accepted
**Date:** 2026-12-18
**Context owners:** TaxPulse Ledger Service

## Context

Posting an invoice to the ledger has to satisfy two guarantees that are easy
to state and hard to get right together:

1. **Exactly-once effect on the ledger.** A client retry (network timeout,
   load-balancer failover, a caller's own retry policy) must never produce a
   second, duplicate set of ledger entries for the same invoice.
2. **Reliable downstream notification.** Once an invoice is posted, other
   systems (GL sync, reporting, notification services) need to find out —
   but the ledger write and the "tell everyone" step cannot be one atomic
   distributed transaction across a SQL database and a message broker.

Naively, you could publish to the message bus directly inside the request
handler after `SaveChangesAsync()` succeeds. This has a well-known failure
mode: the DB transaction commits, then the process crashes (or the broker
call times out) before the publish happens. The ledger entry exists but no
one downstream ever hears about it — silently inconsistent state that is
hard to detect and expensive to reconcile after the fact.

## Decision

### 1. Transactional outbox for ledger events

Every domain event raised by `Invoice.Post()` (via `AggregateRoot.Raise`) is
drained by `AuditSaveChangesInterceptor` and written to the `outbox_messages`
table **inside the same `SaveChangesAsync` call** that persists the
`Invoice`/`LedgerEntry` rows. Because both writes are one SQL transaction,
they commit or roll back together — there is no window where the ledger
entry exists but the outbox row doesn't, or vice versa.

A separate background dispatcher (not included in this submission — see
"Planned Post-Submission Milestones" in the README) polls
`outbox_messages WHERE processed_at_utc IS NULL`, calls `IMessageBus.PublishAsync`,
and stamps `processed_at_utc`. This gives **at-least-once** delivery to
downstream consumers: if the dispatcher crashes mid-publish, the row is
still unprocessed and gets retried. Consumers on the other end must
therefore be idempotent too (standard outbox-pattern consequence) — each
`OutboxMessage.Id` is a stable dedup key for them to use.

### 2. Idempotency keys for the write path itself

The outbox solves "did downstream hear about it exactly once" but not "did
the client's retried HTTP request cause a second invoice to be created."
For that, `PostInvoiceCommandHandler` requires a caller-supplied
`IdempotencyKey` and uses a two-phase protocol against `idempotency_records`:

1. **Reserve** — `TryReserveAsync` attempts to insert `(key, scope)`. A
   unique index on `(key, scope)` is the actual source of truth: if two
   concurrent requests race, exactly one `INSERT` succeeds and the other
   fails with a unique-constraint violation, which `TryReserveAsync`
   translates to `false`. The losing request returns
   `409 Conflict (Ledger.DuplicateIdempotencyKey)` rather than re-running
   the handler.
2. **Complete** — once the invoice is posted and the transaction committed,
   `MarkCompletedAsync` stores the serialized response body against the
   record. A later request with the *same* key short-circuits at
   `TryGetCachedResponseAsync` and replays that stored response instead of
   re-executing business logic — this is what makes a client-side retry of
   an already-succeeded request return the original result instead of an
   error or a duplicate posting.

### 3. Why these are two separate mechanisms

It's tempting to conflate "idempotency key" and "outbox dedup key" into one
thing. They solve different problems at different layers:

- The **idempotency key** is caller-facing and scoped to one logical
  operation ("post this invoice") — it prevents duplicate *domain* effects.
- The **outbox** is internal and scoped to one domain event — it guarantees
  *delivery*, not *application-level* exactly-once-ness, of a side effect
  that already definitely happened exactly once (because the idempotency
  key prevented it from happening twice).

Keeping them separate means the outbox dispatcher doesn't need to know
anything about invoices, idempotency, or tax rules — it only ever sees
"there is an unprocessed row, publish it." That's what keeps it reusable
for every future aggregate in this service, not just `Invoice`.

## Consequences

- **Write-path latency** increases slightly: the reservation is a
  synchronous round-trip before the main handler logic runs. Acceptable
  for an invoice-posting endpoint; would need revisiting for a
  high-throughput, low-latency hot path.
- **Idempotency records accumulate** and need a retention/archival policy
  (not implemented yet — see README milestones). They are small rows, but
  unbounded growth is still a real operational concern.
- **The outbox table is a queue implemented on top of a relational table**,
  which is simple to operate but doesn't scale indefinitely the way a
  purpose-built queue does. For this service's expected volume (invoice
  postings, not high-frequency event streams) that trade-off favors
  simplicity.
- **Consumers of outbox-dispatched messages must be idempotent**, because
  delivery is at-least-once, not exactly-once. This is called out explicitly
  so it isn't rediscovered the hard way in a downstream team's incident
  report.
