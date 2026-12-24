using InvoiceFlow.Payments.Application;

namespace InvoiceFlow.Payments.Infrastructure.Adapters;

internal sealed class TenantTimeZoneProvider : ITenantTimeZoneProvider
{
    private const string IanaTimeZoneId = "Europe/Bucharest";

    public Task<string> GetIanaTimeZoneIdAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(IanaTimeZoneId);
    }
}
