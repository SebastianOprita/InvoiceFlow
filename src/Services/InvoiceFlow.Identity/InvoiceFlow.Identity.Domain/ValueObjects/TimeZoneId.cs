using InvoiceFlow.BuildingBlocks.Domain;

namespace InvoiceFlow.Identity.Domain;

public sealed record TimeZoneId
{
    public const int MaxLength = 128;

    public string Value { get; }

    private TimeZoneId(string value)
    {
        Value = value;
    }

    public static TimeZoneId Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException(DomainErrors.TenantTimeZoneInvalid);

        value = value.Trim();

        if (!IsValid(value))
            throw new DomainException(DomainErrors.TenantTimeZoneInvalid);

        return new TimeZoneId(value.Trim());
    }

    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        value = value.Trim();

        return value.Length <= MaxLength
            && TimeZoneInfo.TryConvertIanaIdToWindowsId(value, out _)
            && TimeZoneInfo.TryFindSystemTimeZoneById(value, out _);
    }


    public override string ToString() => Value;
}
