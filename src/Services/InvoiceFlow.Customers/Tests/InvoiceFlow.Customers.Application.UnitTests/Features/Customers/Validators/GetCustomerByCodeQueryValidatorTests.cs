using FluentValidation.TestHelper;
using Xunit;

namespace InvoiceFlow.Customers.Application.UnitTests.Features.Customers.Validators;

public sealed class GetCustomerByCodeQueryValidatorTests
{
    private readonly GetCustomerByCodeQueryValidator _validator = new();
    private readonly GetCustomerByCodeQuery _query = new(Guid.CreateVersion7(), "CustomerCode");

    [Fact]
    public void Should_Not_Have_Errors_When_Query_Is_Valid()
    {
        var result = _validator.TestValidate(_query);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Should_Have_Error_When_TenantId_Is_Empty()
    {
        var result = _validator.TestValidate(_query with { TenantId = Guid.Empty });

        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Should_Have_Error_When_CustomerCode_Is_Empty(string customerCode)
    {
        var result = _validator.TestValidate(_query with { CustomerCode = customerCode });

        result.ShouldHaveValidationErrorFor(x => x.CustomerCode);
    }
}
