using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TaxPulse.Application.Abstractions;
using TaxPulse.Application.Invoices.Commands;
using TaxPulse.Application.Invoices.Dtos;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.Rules;
using TaxPulse.UnitTests.TestHelpers;
using Xunit;

namespace TaxPulse.UnitTests.Invoices;

/// <summary>
/// Exercises the orchestration logic in isolation from EF Core: idempotency
/// reservation/replay, jurisdiction lookup failure, and the happy path's
/// persistence + idempotency-completion side effects.
/// </summary>
public class PostInvoiceCommandHandlerTests
{
    private readonly Mock<IInvoiceRepository> _invoiceRepository = new();
    private readonly Mock<IJurisdictionRepository> _jurisdictionRepository = new();
    private readonly Mock<IIdempotencyStore> _idempotencyStore = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IClock> _clock = new();
    private readonly ITaxRuleEngine _taxRuleEngine = new TaxRuleEngine();

    private PostInvoiceCommandHandler CreateHandler() => new(
        _invoiceRepository.Object,
        _jurisdictionRepository.Object,
        _idempotencyStore.Object,
        _taxRuleEngine,
        _unitOfWork.Object,
        _clock.Object,
        new LoggerFactory().CreateLogger<PostInvoiceCommandHandler>());

    private static PostInvoiceRequest ValidRequest(string idempotencyKey = "handler-test-key-001") => new(
        CustomerReference: "CUST-0001",
        JurisdictionCode: "IN-RJ",
        CurrencyCode: "INR",
        IdempotencyKey: idempotencyKey,
        Lines: new List<InvoiceLineRequest> { new("Professional services", "SVC-001", 1, 1000.00m) });

    [Fact]
    public async Task Handle_WhenIdempotencyKeyAlreadyCompleted_ReplaysCachedResponseWithoutHittingRepository()
    {
        var request = ValidRequest();
        var cachedResponse = new PostInvoiceResponse(Guid.NewGuid(), "Posted", 1000m, 180m, 1180m, "INR", DateTimeOffset.UtcNow, false);

        _idempotencyStore
            .Setup(s => s.TryGetCachedResponseAsync(request.IdempotencyKey, "post-invoice", It.IsAny<CancellationToken>()))
            .ReturnsAsync(System.Text.Json.JsonSerializer.Serialize(cachedResponse));

        var handler = CreateHandler();
        var result = await handler.Handle(new PostInvoiceCommand(request), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.WasReplayedFromIdempotencyKey.Should().BeTrue();
        result.Value.InvoiceId.Should().Be(cachedResponse.InvoiceId);

        _invoiceRepository.Verify(r => r.Add(It.IsAny<Invoice>()), Times.Never);
        _jurisdictionRepository.Verify(r => r.GetByCodeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenReservationFails_ReturnsDuplicateIdempotencyKeyConflict()
    {
        var request = ValidRequest();

        _idempotencyStore
            .Setup(s => s.TryGetCachedResponseAsync(request.IdempotencyKey, "post-invoice", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _idempotencyStore
            .Setup(s => s.TryReserveAsync(request.IdempotencyKey, "post-invoice", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = CreateHandler();
        var result = await handler.Handle(new PostInvoiceCommand(request), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Ledger.DuplicateIdempotencyKey");
    }

    [Fact]
    public async Task Handle_WhenJurisdictionNotFound_ReturnsJurisdictionNotFoundError()
    {
        var request = ValidRequest();

        _idempotencyStore
            .Setup(s => s.TryGetCachedResponseAsync(request.IdempotencyKey, "post-invoice", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _idempotencyStore
            .Setup(s => s.TryReserveAsync(request.IdempotencyKey, "post-invoice", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _jurisdictionRepository
            .Setup(r => r.GetByCodeAsync(request.JurisdictionCode, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Jurisdiction?)null);

        var handler = CreateHandler();
        var result = await handler.Handle(new PostInvoiceCommand(request), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Invoice.JurisdictionNotFound");
    }

    [Fact]
    public async Task Handle_HappyPath_PersistsInvoiceAndMarksIdempotencyKeyCompleted()
    {
        var request = ValidRequest();
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();

        _idempotencyStore
            .Setup(s => s.TryGetCachedResponseAsync(request.IdempotencyKey, "post-invoice", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);
        _idempotencyStore
            .Setup(s => s.TryReserveAsync(request.IdempotencyKey, "post-invoice", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _jurisdictionRepository
            .Setup(r => r.GetByCodeAsync(request.JurisdictionCode, It.IsAny<CancellationToken>()))
            .ReturnsAsync(jurisdiction);
        _clock.Setup(c => c.UtcNow).Returns(SampleData.EffectiveFrom.AddDays(1));

        var handler = CreateHandler();
        var result = await handler.Handle(new PostInvoiceCommand(request), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TaxableTotal.Should().Be(1000.00m);
        result.Value.TaxTotal.Should().Be(180.00m);
        result.Value.GrandTotal.Should().Be(1180.00m);
        result.Value.WasReplayedFromIdempotencyKey.Should().BeFalse();

        _invoiceRepository.Verify(r => r.Add(It.IsAny<Invoice>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _idempotencyStore.Verify(
            s => s.MarkCompletedAsync(request.IdempotencyKey, "post-invoice", It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
