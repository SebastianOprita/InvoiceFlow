using FluentValidation;
using InvoiceFlow.Payments.Domain;

namespace InvoiceFlow.Payments.Application;

public static class CurrencyValidationExtensions
{
    public static IRuleBuilderOptions<T, string> ValidCurrencyCode<T>(
        this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .Must(CurrencyCode.IsValid)
            .WithMessage(
                "{PropertyName} must be a supported ISO 4217 currency code.");
    }

    public static IRuleBuilderOptions<T, decimal> ValidCurrencyPrecision<T>(
        this IRuleBuilder<T, decimal> ruleBuilder,
        Func<T, string?> currencyCodeSelector)
    {
        ArgumentNullException.ThrowIfNull(currencyCodeSelector);

        return ruleBuilder
            .Must((instance, amount) =>
            {
                if (!CurrencyCode.TryCreate(
                        currencyCodeSelector(instance),
                        out var currencyCode))
                {
                    return true;
                }

                return currencyCode.HasValidPrecision(amount);
            })
            .WithMessage(
                "{PropertyName} has more decimal places than the currency allows.");
    }
}
