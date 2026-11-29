using FluentValidation.TestHelper;
using InvoiceFlow.Products.Application.Features;
using Xunit;

namespace InvoiceFlow.Products.Application.UnitTests.Features.Validators;

public sealed class GetProductByCodeQueryValidatorTests
{
    private readonly GetProductByCodeQueryValidator _validator = new();

    [Fact]
    public void Validate_ShouldNotHaveErrors_WhenQueryIsValid()
    {
        var query = new GetProductByCodeQuery(
            TenantId: Guid.NewGuid(),
            ProductCode: "PROD-001");

        var result = _validator.TestValidate(query);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_ShouldHaveError_WhenTenantIdIsEmpty()
    {
        var query = new GetProductByCodeQuery(
            TenantId: Guid.Empty,
            ProductCode: "PROD-001");

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Validate_ShouldHaveError_WhenProductCodeIsEmpty(string productCode)
    {
        var query = new GetProductByCodeQuery(
            TenantId: Guid.NewGuid(),
            ProductCode: productCode);

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.ProductCode);
    }
}
