# Sample Payloads

## 1. Intra-state Indian supply (CGST + SGST split)

**Jurisdiction seed** (`IN-RJ`, Rajasthan): CGST 9% + SGST 9%, effective 2024-01-01.

`POST /api/v1/invoices`
```json
{
  "customerReference": "CUST-0001",
  "jurisdictionCode": "IN-RJ",
  "currencyCode": "INR",
  "idempotencyKey": "order-service-2026-12-18-00931",
  "lines": [
    {
      "description": "Legal consulting — contract review",
      "sku": "SVC-LEGAL-001",
      "quantity": 1,
      "unitNetAmount": 50000.00
    },
    {
      "description": "Document filing fee",
      "sku": "SVC-FILING-002",
      "quantity": 3,
      "unitNetAmount": 500.00
    }
  ]
}
```

**Response** — `200 OK`
```json
{
  "invoiceId": "b3f5c6a2-9e1d-4b7a-8c3e-1f2a3b4c5d6e",
  "status": "Posted",
  "taxableTotal": 51500.00,
  "taxTotal": 9270.00,
  "grandTotal": 60770.00,
  "currencyCode": "INR",
  "postedAtUtc": "2026-12-18T09:31:02.1140000+00:00",
  "wasReplayedFromIdempotencyKey": false
}
```

A retried request with the **same** `idempotencyKey` returns the identical
body with `"wasReplayedFromIdempotencyKey": true` and performs no new ledger
writes.

## 2. US multi-rate use tax (State + County + City + Special district)

**Jurisdiction seed** (`US-CA-LOSANGELES`): State 6.00%, County 0.25%,
City 1.00%, Special 2.25% — summed with `RoundOnTotal`.

`POST /api/v1/invoices`
```json
{
  "customerReference": "CUST-0042",
  "jurisdictionCode": "US-CA-LOSANGELES",
  "currencyCode": "USD",
  "idempotencyKey": "shopify-webhook-ord-88213",
  "lines": [
    {
      "description": "Industrial sensor kit",
      "sku": "HW-SENSOR-KIT-9",
      "quantity": 4,
      "unitNetAmount": 249.99
    }
  ]
}
```

## 3. Validation failure — RFC 7807 ProblemDetails

`POST /api/v1/invoices` with an empty `lines` array returns `400`:
```json
{
  "type": "https://taxpulse.dev/errors/Request.ValidationFailed",
  "title": "Validation",
  "status": 400,
  "detail": "At least one invoice line is required.",
  "instance": "/api/v1/invoices",
  "errorCode": "Request.ValidationFailed",
  "correlationId": "4f6a2e1c9b8d4a3f"
}
```

## 4. Audit-trail export

`GET /api/v1/ledger/entries/export?from=2026-12-01T00:00:00Z&to=2026-12-18T00:00:00Z&page=1&pageSize=100`
```json
[
  {
    "ledgerEntryId": "7a1b2c3d-4e5f-6071-8293-a4b5c6d7e8f9",
    "invoiceId": "b3f5c6a2-9e1d-4b7a-8c3e-1f2a3b4c5d6e",
    "entryType": "Debit",
    "amount": 60770.00,
    "currencyCode": "INR",
    "glCode": "4000-REVENUE",
    "status": "Posted",
    "reversalOfEntryId": null,
    "postedAtUtc": "2026-12-18T09:31:02.1140000+00:00"
  }
]
```
