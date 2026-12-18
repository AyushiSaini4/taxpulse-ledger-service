using System.Text.Json;
using Microsoft.Extensions.Logging;
using TaxPulse.Application.Abstractions;
using TaxPulse.Application.Abstractions.Messaging;
using TaxPulse.Application.Common;
using TaxPulse.Application.Invoices.Dtos;
using TaxPulse.Domain.Common;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.Errors;
using TaxPulse.Domain.Rules;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Application.Invoices.Commands;

/// <summary>
/// Orchestrates invoice posting: idempotency reservation -&gt; load jurisdiction
/// -&gt; build the Invoice aggregate -&gt; Post() (which computes split tax and
/// generates balancing ledger entries) -&gt; persist -&gt; mark idempotency key
/// complete. All within one DB transaction via IUnitOfWork.SaveChangesAsync.
/// </summary>
public sealed class PostInvoiceCommandHandler : ICommandHandler<PostInvoiceCommand, PostInvoiceResponse>
{
    private const string IdempotencyScope = "post-invoice";

    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IJurisdictionRepository _jurisdictionRepository;
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly ITaxRuleEngine _taxRuleEngine;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ILogger<PostInvoiceCommandHandler> _logger;

    public PostInvoiceCommandHandler(
        IInvoiceRepository invoiceRepository,
        IJurisdictionRepository jurisdictionRepository,
        IIdempotencyStore idempotencyStore,
        ITaxRuleEngine taxRuleEngine,
        IUnitOfWork unitOfWork,
        IClock clock,
        ILogger<PostInvoiceCommandHandler> logger)
    {
        _invoiceRepository = invoiceRepository;
        _jurisdictionRepository = jurisdictionRepository;
        _idempotencyStore = idempotencyStore;
        _taxRuleEngine = taxRuleEngine;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    public async Task<Result<PostInvoiceResponse>> Handle(PostInvoiceCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        var cached = await _idempotencyStore.TryGetCachedResponseAsync(request.IdempotencyKey, IdempotencyScope, cancellationToken);
        if (cached is not null)
        {
            _logger.LogInformation("Idempotency key {IdempotencyKey} already processed; replaying cached response.", request.IdempotencyKey);
            var replayed = JsonSerializer.Deserialize<PostInvoiceResponse>(cached)!;
            return Result.Success(replayed with { WasReplayedFromIdempotencyKey = true });
        }

        var reserved = await _idempotencyStore.TryReserveAsync(request.IdempotencyKey, IdempotencyScope, cancellationToken);
        if (!reserved)
        {
            return Result.Failure<PostInvoiceResponse>(DomainErrors.Ledger.DuplicateIdempotencyKey(request.IdempotencyKey));
        }

        var jurisdiction = await _jurisdictionRepository.GetByCodeAsync(request.JurisdictionCode, cancellationToken);
        if (jurisdiction is null)
            return Result.Failure<PostInvoiceResponse>(DomainErrors.Invoice.JurisdictionNotFound(request.JurisdictionCode));

        var idempotencyKeyResult = IdempotencyKey.Create(request.IdempotencyKey);
        if (idempotencyKeyResult.IsFailure) return Result.Failure<PostInvoiceResponse>(idempotencyKeyResult.Error);

        var jurisdictionCodeResult = JurisdictionCode.Create(request.JurisdictionCode);
        if (jurisdictionCodeResult.IsFailure) return Result.Failure<PostInvoiceResponse>(jurisdictionCodeResult.Error);

        var invoiceResult = Invoice.Create(request.CustomerReference, jurisdictionCodeResult.Value, request.CurrencyCode, idempotencyKeyResult.Value);
        if (invoiceResult.IsFailure) return Result.Failure<PostInvoiceResponse>(invoiceResult.Error);

        var invoice = invoiceResult.Value;

        foreach (var lineRequest in request.Lines)
        {
            var netAmountResult = Money.FromDecimal(lineRequest.UnitNetAmount, request.CurrencyCode);
            if (netAmountResult.IsFailure) return Result.Failure<PostInvoiceResponse>(netAmountResult.Error);

            var lineResult = InvoiceLine.Create(invoice.Id, lineRequest.Description, netAmountResult.Value, lineRequest.Quantity, lineRequest.Sku);
            if (lineResult.IsFailure) return Result.Failure<PostInvoiceResponse>(lineResult.Error);

            var addResult = invoice.AddLine(lineResult.Value);
            if (addResult.IsFailure) return Result.Failure<PostInvoiceResponse>(addResult.Error);
        }

        var postResult = invoice.Post(jurisdiction, _taxRuleEngine, _clock.UtcNow, LedgerGlCodes.Revenue, LedgerGlCodes.TaxPayable);
        if (postResult.IsFailure) return Result.Failure<PostInvoiceResponse>(postResult.Error);

        _invoiceRepository.Add(invoice);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new PostInvoiceResponse(
            invoice.Id,
            invoice.Status.ToString(),
            invoice.TaxableTotal.ToDecimal(),
            invoice.TaxTotal.ToDecimal(),
            invoice.GrandTotal.ToDecimal(),
            invoice.CurrencyCode,
            invoice.PostedAtUtc,
            WasReplayedFromIdempotencyKey: false);

        await _idempotencyStore.MarkCompletedAsync(request.IdempotencyKey, IdempotencyScope, JsonSerializer.Serialize(response), cancellationToken);

        return Result.Success(response);
    }
}
