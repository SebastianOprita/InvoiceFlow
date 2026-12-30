using FluentValidation;
using InvoiceFlow.Payments.Domain;

namespace InvoiceFlow.Payments.Application.Features.Payments.Commands.CreatePayment;

internal sealed class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentCommandValidator()
    {
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.TenantId).NotEmpty();
        RuleFor(x => x.CreatedBy).NotEmpty();
        RuleFor(x => x.CustomerCode).NotEmpty().MaximumLength(36);
        RuleFor(x => x.CurrencyCode)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .ValidCurrencyCode();
        RuleFor(x => x.Amount)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0m)
            .ValidCurrencyPrecision(x => x.CurrencyCode);
        RuleFor(x => x.PaymentMethod).IsInEnum();
        RuleFor(x => x.Reference).MaximumLength(PaymentReference.MaxLength);
        RuleFor(x => x.Notes).MaximumLength(PaymentNotes.MaxLength);
    }
}
