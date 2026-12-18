using FluentValidation;

namespace TaxPulse.Application.Invoices.Commands;

/// <summary>
/// Request-shape validation only (required fields, ranges, list bounds).
/// Business-rule validation (jurisdiction exists, invoice not already posted,
/// duplicate idempotency key) is intentionally left to the domain/handler,
/// since those require a database round-trip FluentValidation rules
/// shouldn't perform synchronously on every request.
/// </summary>
public sealed class PostInvoiceCommandValidator : AbstractValidator<PostInvoiceCommand>
{
    public PostInvoiceCommandValidator()
    {
        RuleFor(c => c.Request.CustomerReference)
            .NotEmpty().WithMessage("Customer reference is required.")
            .MaximumLength(256);

        RuleFor(c => c.Request.JurisdictionCode)
            .NotEmpty().WithMessage("Jurisdiction code is required.")
            .MaximumLength(32);

        RuleFor(c => c.Request.CurrencyCode)
            .NotEmpty()
            .Length(3).WithMessage("Currency code must be a 3-letter ISO 4217 code.");

        RuleFor(c => c.Request.IdempotencyKey)
            .NotEmpty().WithMessage("Idempotency-Key is required for a posting operation.")
            .Length(8, 128);

        RuleFor(c => c.Request.Lines)
            .NotEmpty().WithMessage("At least one invoice line is required.")
            .Must(lines => lines.Count <= 500).WithMessage("An invoice cannot contain more than 500 lines.");

        RuleForEach(c => c.Request.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(512);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitNetAmount).GreaterThanOrEqualTo(0);
        });
    }
}
