using System.Text.Json.Serialization;

namespace InvoiceFlow.Identity.Api;

public record CreateTenantRequest(
    [property: JsonRequired] string Name,
    [property: JsonRequired] string Slug,
    [property: JsonRequired] string TimeZoneId);
public record UpdateTenantRequest(
    [property: JsonRequired] string Name);

public record ChangeTenantTimeZoneIdRequest(
    [property: JsonRequired] string TimeZoneId);
