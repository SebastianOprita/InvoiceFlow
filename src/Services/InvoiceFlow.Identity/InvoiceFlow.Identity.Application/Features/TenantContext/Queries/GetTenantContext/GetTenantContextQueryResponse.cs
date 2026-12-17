namespace InvoiceFlow.Identity.Application;

public sealed record GetTenantContextQueryResponse(
    Guid TenantId,
    string TimeZoneId);
