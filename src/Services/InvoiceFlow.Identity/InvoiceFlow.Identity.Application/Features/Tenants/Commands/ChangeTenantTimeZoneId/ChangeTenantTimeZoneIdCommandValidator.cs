using FluentValidation;
using InvoiceFlow.Identity.Domain;

namespace InvoiceFlow.Identity.Application;

internal sealed class ChangeTenantTimeZoneIdCommandValidator : AbstractValidator<ChangeTenantTimeZoneIdCommand>
{
    public ChangeTenantTimeZoneIdCommandValidator()
    {
        RuleFor(x => x.TenantId)
            .NotEmpty();

        RuleFor(x => x.TimeZoneId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(TimeZoneId.IsValid)
            .WithMessage("Invalid IANA time zone identifier.");
    }
}
