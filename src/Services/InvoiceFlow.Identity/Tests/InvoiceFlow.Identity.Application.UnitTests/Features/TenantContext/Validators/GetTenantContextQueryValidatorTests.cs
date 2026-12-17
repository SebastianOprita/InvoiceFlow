using FluentValidation.TestHelper;
using Xunit;

namespace InvoiceFlow.Identity.Application.UnitTests.Features.TenantContext;

public sealed class GetTenantContextQueryValidatorTests
{
    private readonly GetTenantContextQueryValidator _validator = new();

    [Fact]
    public void Should_Have_Error_When_TenantId_Is_Empty()
    {
        var result = _validator.TestValidate(new GetTenantContextQuery(Guid.Empty));

        result.ShouldHaveValidationErrorFor(x => x.TenantId);
    }

    [Fact]
    public void Should_Not_Have_Error_When_Query_Is_Valid()
    {
        var result = _validator.TestValidate(new GetTenantContextQuery(Guid.CreateVersion7()));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
