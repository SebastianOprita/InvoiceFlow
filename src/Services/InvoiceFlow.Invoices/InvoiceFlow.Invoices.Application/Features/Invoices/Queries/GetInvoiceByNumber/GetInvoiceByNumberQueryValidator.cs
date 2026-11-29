using FluentValidation;

namespace InvoiceFlow.Invoices.Application;

internal sealed class GetInvoiceByNumberQueryValidator : AbstractValidator<GetInvoiceByNumberQuery>
{
    public GetInvoiceByNumberQueryValidator()
    {
        RuleFor(c => c.TenantId).NotEmpty();
        RuleFor(c => c.InvoiceNumber).NotEmpty();
    }
}
