using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Identity.Domain;
using MediatR;

namespace InvoiceFlow.Identity.Application;

internal class ChangeTenantTimeZoneIdCommandHandler(
    IUnitOfWork unitOfWork,
    ITenantsRepository tenantsRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ChangeTenantTimeZoneIdCommand, Result<TenantDto>>
{
    public async Task<Result<TenantDto>> Handle(ChangeTenantTimeZoneIdCommand cmd, CancellationToken cancellationToken)
    {
        var timezoneId = TimeZoneId.Create(cmd.TimeZoneId);

        var tenant = await tenantsRepository.GetTrackedTenantByIdAsync(cmd.TenantId, cancellationToken);

        if (tenant is null)
            return Result<TenantDto>.Failure(ApplicationErrors.TenantNotFound);

        tenant.ChangeTimeZone(timezoneId, timeProvider.GetUtcNow());
        var result = await unitOfWork.SaveChangesAsync(cancellationToken);

        if (result.IsFailure)
            return Result<TenantDto>.Failure(result);

        return Result<TenantDto>.Success(tenant.ToDto());
    }
}
