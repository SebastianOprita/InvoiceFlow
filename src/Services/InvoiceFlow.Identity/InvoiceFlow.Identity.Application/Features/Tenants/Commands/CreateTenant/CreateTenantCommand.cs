using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Identity.Application;

public sealed record CreateTenantCommand(
    string Name,
    string Slug,
    string TimeZoneId)
    : IRequest<Result<TenantDto>>;
