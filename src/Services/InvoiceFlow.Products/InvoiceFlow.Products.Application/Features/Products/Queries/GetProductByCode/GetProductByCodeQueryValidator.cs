using FluentValidation;

namespace InvoiceFlow.Products.Application;

internal sealed class GetProductByCodeQueryValidator : AbstractValidator<GetProductByCodeQuery>
{
    public GetProductByCodeQueryValidator()
    {
        RuleFor(c => c.TenantId).NotEmpty();
        RuleFor(c => c.ProductCode).NotEmpty();
    }
}
