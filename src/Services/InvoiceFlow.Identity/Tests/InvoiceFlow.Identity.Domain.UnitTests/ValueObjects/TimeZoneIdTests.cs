using FluentAssertions;
using InvoiceFlow.BuildingBlocks.Domain;
using Xunit;

namespace InvoiceFlow.Identity.Domain.UnitTests.ValueObjects;

public sealed class TimeZoneIdTests
{
    [Fact]
    public void Create_WithValidIanaId_ShouldCreateTimeZoneId()
    {
        var timeZoneId = TimeZoneId.Create("Europe/Bucharest");

        timeZoneId.Value.Should().Be("Europe/Bucharest");
        timeZoneId.ToString().Should().Be("Europe/Bucharest");
    }

    [Fact]
    public void Create_ShouldTrimValue()
    {
        var timeZoneId = TimeZoneId.Create("  Europe/Bucharest  ");

        timeZoneId.Value.Should().Be("Europe/Bucharest");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData(null)]
    [InlineData("Not/A_TimeZone")]
    public void Create_WithMissingOrInvalidId_ShouldThrowDomainException(string? value)
    {
        var act = () => TimeZoneId.Create(value!);

        act.Should()
            .Throw<DomainException>()
            .WithDomainError(DomainErrors.TenantTimeZoneInvalid);
    }

    [Fact]
    public void Create_WithIdLongerThanMaxLength_ShouldThrowDomainException()
    {
        var value = new string('a', TimeZoneId.MaxLength + 1);

        var act = () => TimeZoneId.Create(value);

        act.Should()
            .Throw<DomainException>()
            .WithDomainError(DomainErrors.TenantTimeZoneInvalid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("Not/A_TimeZone")]
    public void IsValid_WithMissingOrInvalidId_ShouldReturnFalse(string? value)
    {
        TimeZoneId.IsValid(value).Should().BeFalse();
    }

    [Fact]
    public void IsValid_WithValidIanaId_ShouldReturnTrue()
    {
        TimeZoneId.IsValid("Europe/Bucharest").Should().BeTrue();
    }
}
