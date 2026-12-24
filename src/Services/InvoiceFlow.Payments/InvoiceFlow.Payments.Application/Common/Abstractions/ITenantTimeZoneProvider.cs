namespace InvoiceFlow.Payments.Application;

public interface ITenantTimeZoneProvider
{
    Task<string> GetIanaTimeZoneIdAsync(
        Guid tenantId,
        CancellationToken cancellationToken);
}
