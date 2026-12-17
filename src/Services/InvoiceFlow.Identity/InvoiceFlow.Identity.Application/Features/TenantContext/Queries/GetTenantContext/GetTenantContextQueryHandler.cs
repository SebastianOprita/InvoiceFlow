using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Identity.Application;

internal class GetTenantContextQueryHandler(ITenantsRepository tenantsRepository)
    : IRequestHandler<GetTenantContextQuery, Result<GetTenantContextQueryResponse>>
{
    public async Task<Result<GetTenantContextQueryResponse>> Handle(GetTenantContextQuery qry, CancellationToken cancellationToken)
    {
        var tenantContext = await tenantsRepository.GetTenantByIdAsync(qry.TenantId, cancellationToken);

        if (tenantContext == null)
            return Result<GetTenantContextQueryResponse>.Failure(ApplicationErrors.TenantNotFound);

        return Result<GetTenantContextQueryResponse>.Success(
            new GetTenantContextQueryResponse(
                TenantId: tenantContext.Id,
                TimeZoneId: tenantContext.TimeZoneId.Value));
    }
}
