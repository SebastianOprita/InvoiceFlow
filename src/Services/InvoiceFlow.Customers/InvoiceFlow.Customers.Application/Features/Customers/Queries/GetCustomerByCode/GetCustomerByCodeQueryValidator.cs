using FluentValidation;

namespace InvoiceFlow.Customers.Application;

internal sealed class GetCustomerByCodeQueryValidator : AbstractValidator<GetCustomerByCodeQuery>
{
    public GetCustomerByCodeQueryValidator()
    {
        RuleFor(c => c.TenantId).NotEmpty();
        RuleFor(c => c.CustomerCode).NotEmpty();
    }
}
