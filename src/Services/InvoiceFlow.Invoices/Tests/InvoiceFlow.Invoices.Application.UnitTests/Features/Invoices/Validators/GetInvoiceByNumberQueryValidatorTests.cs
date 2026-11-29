using FluentValidation.TestHelper;
using Xunit;

namespace InvoiceFlow.Invoices.Application.UnitTests;

public sealed class GetInvoiceByNumberQueryValidatorTests
{
    private readonly GetInvoiceByNumberQueryValidator _validator = new();
    private readonly GetInvoiceByNumberQuery _validQuery = new(InvoiceTestData.TenantId, "INV-001");

    [Fact]
    public void Should_Not_Have_Errors_When_Query_Is_Valid()
    {
        var result = _validator.TestValidate(_validQuery);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_Have_Error_When_TenantId_Is_Empty()
    {
        var result = _validator.TestValidate(_validQuery with { TenantId = Guid.Empty });

        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Should_Have_Error_When_InvoiceNumber_Is_Empty(string invoiceNumber)
    {
        var result = _validator.TestValidate(_validQuery with { InvoiceNumber = invoiceNumber });

        result.ShouldHaveValidationErrorFor(x => x.InvoiceNumber);
    }
}
