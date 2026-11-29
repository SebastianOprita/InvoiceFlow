using FluentValidation;

namespace InvoiceFlow.Payments.Application;

internal sealed class GetPaymentByNumberQueryValidator : AbstractValidator<GetPaymentByNumberQuery>
{
    public GetPaymentByNumberQueryValidator()
    {
        RuleFor(c => c.TenantId).NotEmpty();
        RuleFor(c => c.PaymentNumber).NotEmpty();
    }
}
