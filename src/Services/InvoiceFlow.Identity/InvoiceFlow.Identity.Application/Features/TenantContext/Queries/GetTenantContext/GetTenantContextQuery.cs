using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Identity.Application;

public sealed record GetTenantContextQuery(
    Guid TenantId)
    : IRequest<Result<GetTenantContextQueryResponse>>;
