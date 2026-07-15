using FluentAssertions;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Tests;

public sealed class Ean13Tests
{
    [Theory]
    [InlineData("")]
    [InlineData("123456789012")]
    [InlineData("12345678901234")]
    [InlineData("12345678901A3")]
    public void Constructor_WhenValueIsNotExactlyThirteenDigits_ShouldThrowDomainException(
        string invalidValue)
    {
        var action = () => new Ean13(invalidValue);

        action.Should()
            .Throw<DomainException>()
            .WithMessage("An EAN-13 must contain exactly 13 digits.");
    }

    [Fact]
    public void Constructor_WhenValueContainsThirteenDigits_ShouldCreateEan13()
    {
        const string value = "1234567890123";

        var ean13 = new Ean13(value);

        ean13.Value.Should().Be(value);
    }
}
