using InvoiceFlow.BuildingBlocks.Currency;
using InvoiceFlow.BuildingBlocks.Domain;

namespace InvoiceFlow.Payments.Domain;

public sealed record CurrencyCode
{
    public const int MaxLength = 3;

    public string Value { get; }

    public CurrencyDefinition Definition => Iso4217.Get(Value);

    public byte DecimalPlaces => Definition.DecimalPlaces;

    public short NumericCode => Definition.NumericCode;

    private CurrencyCode(string value)
    {
        Value = value;
    }

    public static CurrencyCode Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(DomainErrors.CurrencyCodeRequired);

        if (!TryCreate(value, out var currencyCode))
            throw new DomainException(DomainErrors.CurrencyCodeInvalid);

        return currencyCode;
    }

    public static bool IsValid(string? value)
    {
        return TryNormalize(value, out _);
    }

    public static bool TryCreate(
        string? value,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)]
        out CurrencyCode? currencyCode)
    {
        currencyCode = null;

        if (!TryNormalize(value, out var normalized))
            return false;

        currencyCode = new CurrencyCode(normalized);

        return true;
    }

    public bool HasValidPrecision(decimal amount)
    {
        return amount == decimal.Round(
            amount,
            DecimalPlaces,
            MidpointRounding.ToEven);
    }

    private static bool TryNormalize(
        string? value,
        out string normalized)
    {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        normalized = value.Trim().ToUpperInvariant();

        return normalized.Length == MaxLength
            && Iso4217.TryGet(normalized, out _);
    }


    public override string ToString() => Value;
}
