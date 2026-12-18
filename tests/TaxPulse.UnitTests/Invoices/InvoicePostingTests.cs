using FluentAssertions;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.Enums;
using TaxPulse.Domain.Rules;
using TaxPulse.Domain.ValueObjects;
using TaxPulse.UnitTests.TestHelpers;
using Xunit;

namespace TaxPulse.UnitTests.Invoices;

public class InvoicePostingTests
{
    private readonly ITaxRuleEngine _engine = new TaxRuleEngine();

    private Invoice BuildDraftInvoice(string idempotencyKey = "post-invoice-key-001")
    {
        var invoice = Invoice.Create(
            "CUST-0001",
            JurisdictionCode.Create("IN-RJ").Value,
            "INR",
            IdempotencyKey.Create(idempotencyKey).Value).Value;

        var line = InvoiceLine.Create(
            invoice.Id,
            "Professional services",
            Money.FromDecimal(1000.00m, "INR").Value,
            quantity: 1,
            sku: "SVC-001").Value;

        invoice.AddLine(line);
        return invoice;
    }

    [Fact]
    public void Post_WithValidDraftInvoice_ComputesTotalsAndGeneratesBalancingLedgerEntries()
    {
        var invoice = BuildDraftInvoice();
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();

        var result = invoice.Post(jurisdiction, _engine, SampleData.EffectiveFrom.AddDays(1), "4000-REVENUE", "2100-TAX-PAYABLE");

        result.IsSuccess.Should().BeTrue();
        invoice.Status.Should().Be(InvoiceStatus.Posted);
        invoice.TaxableTotal.ToDecimal().Should().Be(1000.00m);
        invoice.TaxTotal.ToDecimal().Should().Be(180.00m); // 9% CGST + 9% SGST
        invoice.GrandTotal.ToDecimal().Should().Be(1180.00m);

        invoice.LedgerEntries.Should().HaveCount(3);
        invoice.LedgerEntries.Should().ContainSingle(e => e.EntryType == LedgerEntryType.Debit && e.Amount.ToDecimal() == 1180.00m);
        invoice.LedgerEntries.Should().ContainSingle(e => e.EntryType == LedgerEntryType.Credit && e.GlCode == "4000-REVENUE" && e.Amount.ToDecimal() == 1000.00m);
        invoice.LedgerEntries.Should().ContainSingle(e => e.EntryType == LedgerEntryType.Credit && e.GlCode == "2100-TAX-PAYABLE" && e.Amount.ToDecimal() == 180.00m);

        // Double-entry invariant: debit total must equal the sum of credits.
        var debitTotal = invoice.LedgerEntries.Where(e => e.EntryType == LedgerEntryType.Debit).Sum(e => e.Amount.ToDecimal());
        var creditTotal = invoice.LedgerEntries.Where(e => e.EntryType == LedgerEntryType.Credit).Sum(e => e.Amount.ToDecimal());
        debitTotal.Should().Be(creditTotal);
    }

    [Fact]
    public void Post_RaisesInvoicePostedAndLedgerEntryCreatedDomainEvents()
    {
        var invoice = BuildDraftInvoice();
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();

        invoice.Post(jurisdiction, _engine, SampleData.EffectiveFrom.AddDays(1), "4000-REVENUE", "2100-TAX-PAYABLE");

        // 3 LedgerEntryCreated (debit + 2 credits) + 1 InvoicePosted
        invoice.DomainEvents.Should().HaveCount(4);
    }

    [Fact]
    public void Post_CalledTwiceOnSameInstance_SecondCallFailsWithAlreadyPosted()
    {
        var invoice = BuildDraftInvoice();
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();

        invoice.Post(jurisdiction, _engine, SampleData.EffectiveFrom.AddDays(1), "4000-REVENUE", "2100-TAX-PAYABLE");
        var secondAttempt = invoice.Post(jurisdiction, _engine, SampleData.EffectiveFrom.AddDays(2), "4000-REVENUE", "2100-TAX-PAYABLE");

        secondAttempt.IsFailure.Should().BeTrue();
        secondAttempt.Error.Code.Should().Be("Invoice.AlreadyPosted");
    }

    [Fact]
    public void Post_WithNoLines_FailsWithNoLines()
    {
        var invoice = Invoice.Create(
            "CUST-0002",
            JurisdictionCode.Create("IN-RJ").Value,
            "INR",
            IdempotencyKey.Create("post-invoice-key-002").Value).Value;

        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();

        var result = invoice.Post(jurisdiction, _engine, SampleData.EffectiveFrom.AddDays(1), "4000-REVENUE", "2100-TAX-PAYABLE");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Invoice.NoLines");
    }

    [Fact]
    public void LedgerEntry_Reverse_CreatesOppositeAmountAdjustmentAndMarksOriginalReversed()
    {
        var invoice = BuildDraftInvoice();
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();
        invoice.Post(jurisdiction, _engine, SampleData.EffectiveFrom.AddDays(1), "4000-REVENUE", "2100-TAX-PAYABLE");

        var debitEntry = invoice.LedgerEntries.Single(e => e.EntryType == LedgerEntryType.Debit);

        var reversalResult = debitEntry.Reverse("4000-REVENUE");

        reversalResult.IsSuccess.Should().BeTrue();
        reversalResult.Value.EntryType.Should().Be(LedgerEntryType.Adjustment);
        reversalResult.Value.Amount.ToDecimal().Should().Be(-debitEntry.Amount.ToDecimal());
        reversalResult.Value.ReversalOfEntryId.Should().Be(debitEntry.Id);
        debitEntry.Status.Should().Be(LedgerEntryStatus.Reversed);
    }

    [Fact]
    public void LedgerEntry_ReverseCalledTwice_SecondCallFails()
    {
        var invoice = BuildDraftInvoice();
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();
        invoice.Post(jurisdiction, _engine, SampleData.EffectiveFrom.AddDays(1), "4000-REVENUE", "2100-TAX-PAYABLE");

        var debitEntry = invoice.LedgerEntries.Single(e => e.EntryType == LedgerEntryType.Debit);
        debitEntry.Reverse("4000-REVENUE");

        var secondReversal = debitEntry.Reverse("4000-REVENUE");

        secondReversal.IsFailure.Should().BeTrue();
        secondReversal.Error.Code.Should().Be("Ledger.EntryAlreadyReversed");
    }
}
