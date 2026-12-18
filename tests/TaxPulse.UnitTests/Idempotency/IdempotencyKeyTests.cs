using FluentAssertions;
using TaxPulse.Domain.ValueObjects;
using Xunit;

namespace TaxPulse.UnitTests.Idempotency;

public class IdempotencyKeyTests
{
    [Fact]
    public void Create_WithValidKey_Succeeds()
    {
        var result = IdempotencyKey.Create("a-valid-key-123");

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("a-valid-key-123");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("short")] // < 8 chars
    public void Create_WithInvalidKey_Fails(string key)
    {
        var result = IdempotencyKey.Create(key);

        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Create_WithKeyLongerThan128Characters_Fails()
    {
        var tooLong = new string('a', 129);

        var result = IdempotencyKey.Create(tooLong);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("IdempotencyKey.InvalidLength");
    }

    [Fact]
    public void TwoKeys_WithSameValue_AreEqual()
    {
        var a = IdempotencyKey.Create("duplicate-key-001").Value;
        var b = IdempotencyKey.Create("duplicate-key-001").Value;

        a.Should().Be(b);
    }

    [Fact]
    public void TwoKeys_WithDifferentValue_AreNotEqual()
    {
        var a = IdempotencyKey.Create("duplicate-key-001").Value;
        var b = IdempotencyKey.Create("duplicate-key-002").Value;

        a.Should().NotBe(b);
    }
}
