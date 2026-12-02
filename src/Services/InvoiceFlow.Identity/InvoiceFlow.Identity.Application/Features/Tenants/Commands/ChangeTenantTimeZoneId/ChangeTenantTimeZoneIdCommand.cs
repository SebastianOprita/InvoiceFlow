using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Identity.Application;

public sealed record ChangeTenantTimeZoneIdCommand(
    Guid TenantId,
    string TimeZoneId)
    : IRequest<Result<TenantDto>>;
