using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Invoices.Domain;
using MediatR;

namespace InvoiceFlow.Invoices.Application;

internal sealed class IssueInvoiceCommandHandler(
    IInvoicesRepository invoiceRepository,
    IInvoiceNumbersRepository invoiceNumberRepository,
    IUnitOfWork unitOfWork,
    ITenantTimeZoneProvider tenantTimeZoneProvider,
    TimeProvider timeProvider)
    : IRequestHandler<IssueInvoiceCommand, Result>
{
    public async Task<Result> Handle(
        IssueInvoiceCommand cmd,
        CancellationToken cancellationToken)
    {
        var invoiceValidationResult = await ValidateInvoice(
            cmd.TenantId,
            cmd.InvoiceId,
            cancellationToken);

        if (invoiceValidationResult.IsFailure)
            return invoiceValidationResult;

        if (invoiceValidationResult.Value == InvoiceStatus.Issued)
            return Result.Success();

        var issueTimeResult = await GetTenantIssueTimeAsync(
            cmd.TenantId,
            cancellationToken);

        if (issueTimeResult.IsFailure)
            return issueTimeResult;

        var issueDate = issueTimeResult.Value.IssueDate;
        var issuedAtUtc = issueTimeResult.Value.IssuedAtUtc;

        var result = await unitOfWork.ExecuteInTransactionAsync(
        async ct => 
        {
            var invoice = await invoiceRepository.GetInvoiceWithLockAsync(
                cmd.TenantId,
                cmd.InvoiceId,
                ct);

            if (invoice is null)
                return Result.Failure(ApplicationErrors.InvoiceNotFound);
                
            if (invoice.Status == InvoiceStatus.Issued)
                return Result.Success();

            if (invoice.Status != InvoiceStatus.Draft)
                return Result.Failure(ApplicationErrors.InvoiceCannotBeIssued);

            var invoiceNumber =
                await invoiceNumberRepository.AllocateNextWithLockAsync(
                    cmd.TenantId,
                    FiscalYear.Create(issueDate.Year),
                    ct);

            invoice.Issue(InvoiceNumber.Create(invoiceNumber), issueDate, issuedAtUtc);

            return await unitOfWork.SaveChangesAsync(ct);
        },
        cancellationToken);

        if (result.IsFailure && result.Error == ApplicationErrors.ConcurrencyConflict)
        {
            unitOfWork.ClearTrackedChanges();

            var currentInvoice = await invoiceRepository.GetInvoiceByIdAsync(
                cmd.TenantId,
                cmd.InvoiceId,
                cancellationToken);

            if (currentInvoice?.Status == InvoiceStatus.Issued)
                return Result.Success();
        }

        return result;
    }

    private async Task<Result<InvoiceStatus>> ValidateInvoice(Guid tenantId, Guid invoiceId, CancellationToken cancellationToken)
    {
        var currentInvoice = await invoiceRepository.GetInvoiceByIdAsync(
            tenantId,
            invoiceId,
            cancellationToken);

        if (currentInvoice is null)
            return Result<InvoiceStatus>.Failure(ApplicationErrors.InvoiceNotFound);

        if (currentInvoice.Status is not (InvoiceStatus.Draft or InvoiceStatus.Issued))
            return Result<InvoiceStatus>.Failure(ApplicationErrors.InvoiceCannotBeIssued);

        return Result<InvoiceStatus>.Success(currentInvoice.Status);
    }

    private async Task<Result<(DateOnly IssueDate, DateTimeOffset IssuedAtUtc)>> GetTenantIssueTimeAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var tenantTimeZoneId = await tenantTimeZoneProvider.GetIanaTimeZoneIdAsync(
            tenantId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(tenantTimeZoneId))
        {
            return Result<(DateOnly IssueDate, DateTimeOffset IssuedAtUtc)>.Failure(
                ApplicationErrors.TenantTimeZoneUnavailable);
        }

        TimeZoneInfo? tenantTimeZone;
        try
        {
            if (!TimeZoneInfo.TryFindSystemTimeZoneById(
                    tenantTimeZoneId,
                    out tenantTimeZone) ||
                tenantTimeZone is null)
            {
                return Result<(DateOnly IssueDate, DateTimeOffset IssuedAtUtc)>.Failure(
                    ApplicationErrors.TenantTimeZoneUnavailable);
            }
        }
        catch (Exception exception) when (
            exception is TimeZoneNotFoundException or
                InvalidTimeZoneException or
                ArgumentException or
                System.Security.SecurityException)
        {
            return Result<(DateOnly IssueDate, DateTimeOffset IssuedAtUtc)>.Failure(
                ApplicationErrors.TenantTimeZoneUnavailable);
        }

        var issuedAtUtc = timeProvider.GetUtcNow();
        DateTimeOffset tenantLocalNow;
        try
        {
            tenantLocalNow = TimeZoneInfo.ConvertTime(issuedAtUtc, tenantTimeZone);
        }
        catch (Exception exception) when (
            exception is InvalidTimeZoneException or
                ArgumentException or
                System.Security.SecurityException)
        {
            return Result<(DateOnly IssueDate, DateTimeOffset IssuedAtUtc)>.Failure(
                ApplicationErrors.TenantTimeZoneUnavailable);
        }

        if (tenantLocalNow == DateTimeOffset.MinValue ||
            tenantLocalNow == DateTimeOffset.MaxValue)
        {
            return Result<(DateOnly IssueDate, DateTimeOffset IssuedAtUtc)>.Failure(
                ApplicationErrors.TenantTimeZoneUnavailable);
        }

        var issueDate = DateOnly.FromDateTime(tenantLocalNow.DateTime);

        return Result<(DateOnly IssueDate, DateTimeOffset IssuedAtUtc)>.Success(
            (issueDate, issuedAtUtc));
    }
}
