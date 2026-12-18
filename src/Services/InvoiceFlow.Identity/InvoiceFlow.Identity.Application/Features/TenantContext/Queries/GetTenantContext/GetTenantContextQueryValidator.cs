using FluentValidation;

namespace InvoiceFlow.Identity.Application;

internal sealed class GetTenantContextQueryValidator : AbstractValidator<GetTenantContextQuery>
{
    public GetTenantContextQueryValidator()
    {
        RuleFor(x => x.TenantId)
            .NotEmpty();
    }
}
