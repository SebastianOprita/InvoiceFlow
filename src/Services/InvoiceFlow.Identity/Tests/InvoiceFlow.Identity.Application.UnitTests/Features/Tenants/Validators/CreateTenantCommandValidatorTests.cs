using FluentValidation.TestHelper;
using Xunit;

namespace InvoiceFlow.Identity.Application.UnitTests.Features.PlatformTenants;

public class CreateTenantCommandValidatorTests
{
    private readonly CreateTenantCommandValidator _validator = new();

    [Fact]
    public void Should_Have_Error_When_Name_Is_Empty()
    {
        // Arrange
        var command = new CreateTenantCommand
        (
            string.Empty,
            "valid-slug",
            "Europe/Bucharest"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void Should_Have_Error_When_Slug_Is_Empty()
    {
        // Arrange
        var command = new CreateTenantCommand
        (
            "Valid Tenant",
            string.Empty,
            "Europe/Bucharest"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Slug);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Not/A_TimeZone")]
    public void Should_Have_Error_When_TimeZoneId_Is_Missing_Or_Invalid(string timeZoneId)
    {
        var command = new CreateTenantCommand(
            "Valid Tenant",
            "valid-slug",
            timeZoneId);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.TimeZoneId);
    }

    [Fact]
    public void Should_Not_Have_Errors_When_Command_Is_Valid()
    {
        // Arrange
        var command = new CreateTenantCommand
        (
            "Valid Tenant",
            "valid-slug",
            "Europe/Bucharest"
        );

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
