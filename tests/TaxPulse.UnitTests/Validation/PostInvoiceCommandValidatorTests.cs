using FluentAssertions;
using TaxPulse.Application.Invoices.Commands;
using TaxPulse.Application.Invoices.Dtos;
using Xunit;

namespace TaxPulse.UnitTests.Validation;

public class PostInvoiceCommandValidatorTests
{
    private readonly PostInvoiceCommandValidator _validator = new();

    private static PostInvoiceRequest ValidRequest() => new(
        CustomerReference: "CUST-0001",
        JurisdictionCode: "IN-RJ",
        CurrencyCode: "INR",
        IdempotencyKey: "a-sufficiently-long-key-001",
        Lines: new List<InvoiceLineRequest>
        {
            new("Professional services", "SVC-001", 1, 1000.00m)
        });

    [Fact]
    public void Validate_WithValidRequest_HasNoErrors()
    {
        var command = new PostInvoiceCommand(ValidRequest());

        var result = _validator.Validate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithMissingCustomerReference_HasError()
    {
        var command = new PostInvoiceCommand(ValidRequest() with { CustomerReference = "" });

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains(nameof(PostInvoiceRequest.CustomerReference)));
    }

    [Fact]
    public void Validate_WithShortIdempotencyKey_HasError()
    {
        var command = new PostInvoiceCommand(ValidRequest() with { IdempotencyKey = "short" });

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains(nameof(PostInvoiceRequest.IdempotencyKey)));
    }

    [Fact]
    public void Validate_WithInvalidCurrencyCodeLength_HasError()
    {
        var command = new PostInvoiceCommand(ValidRequest() with { CurrencyCode = "US" });

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains(nameof(PostInvoiceRequest.CurrencyCode)));
    }

    [Fact]
    public void Validate_WithNoLines_HasError()
    {
        var command = new PostInvoiceCommand(ValidRequest() with { Lines = new List<InvoiceLineRequest>() });

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.Contains(nameof(PostInvoiceRequest.Lines)));
    }

    [Fact]
    public void Validate_WithTooManyLines_HasError()
    {
        var tooManyLines = Enumerable.Range(0, 501)
            .Select(i => new InvoiceLineRequest($"Line {i}", $"SKU-{i}", 1, 10.00m))
            .ToList();

        var command = new PostInvoiceCommand(ValidRequest() with { Lines = tooManyLines });

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithZeroQuantityLine_HasError()
    {
        var command = new PostInvoiceCommand(ValidRequest() with
        {
            Lines = new List<InvoiceLineRequest> { new("Bad line", "SKU-X", 0, 10.00m) }
        });

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithNegativeUnitAmount_HasError()
    {
        var command = new PostInvoiceCommand(ValidRequest() with
        {
            Lines = new List<InvoiceLineRequest> { new("Bad line", "SKU-X", 1, -5.00m) }
        });

        var result = _validator.Validate(command);

        result.IsValid.Should().BeFalse();
    }
}
