using FluentValidation.TestHelper;
using Xunit;

namespace InvoiceFlow.Identity.Application.UnitTests.Features.PlatformTenants;

public sealed class ChangeTenantTimeZoneIdCommandValidatorTests
{
    private readonly ChangeTenantTimeZoneIdCommandValidator _validator = new();

    [Fact]
    public void Should_Have_Error_When_TenantId_Is_Empty()
    {
        var command = new ChangeTenantTimeZoneIdCommand(Guid.Empty, "Europe/Bucharest");

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Not/A_TimeZone")]
    public void Should_Have_Error_When_TimeZoneId_Is_Missing_Or_Invalid(string timeZoneId)
    {
        var command = new ChangeTenantTimeZoneIdCommand(Guid.CreateVersion7(), timeZoneId);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.TimeZoneId);
    }

    [Fact]
    public void Should_Not_Have_Errors_When_Command_Is_Valid()
    {
        var command = new ChangeTenantTimeZoneIdCommand(
            Guid.CreateVersion7(),
            "Europe/Bucharest");

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
