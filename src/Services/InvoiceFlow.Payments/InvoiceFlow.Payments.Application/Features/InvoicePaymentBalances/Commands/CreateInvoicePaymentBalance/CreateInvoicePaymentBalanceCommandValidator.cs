using FluentValidation;
using InvoiceFlow.Payments.Domain;

namespace InvoiceFlow.Payments.Application;

internal sealed class CreateInvoicePaymentBalanceCommandValidator
    : AbstractValidator<CreateInvoicePaymentBalanceCommand>
{
    public CreateInvoicePaymentBalanceCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();
        RuleFor(x => x.InvoiceId).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.InvoiceNumber)
            .NotEmpty()
            .MaximumLength(InvoiceNumber.MaxLength);
        RuleFor(x => x.CurrencyCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .ValidCurrencyCode();

        RuleFor(x => x.TotalAmount)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0m)
            .ValidCurrencyPrecision(x => x.CurrencyCode);

        RuleFor(x => x.CreatedAtUtc).NotEqual(default(DateTimeOffset));
    }
}
