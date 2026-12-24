using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Payments.Domain;
using MediatR;

namespace InvoiceFlow.Payments.Application;

internal sealed class PostPaymentCommandHandler(
    IPaymentsRepository paymentsRepository,
    IPaymentNumbersRepository paymentNumbersRepository,
    IUnitOfWork unitOfWork,
    ITenantTimeZoneProvider tenantTimeZoneProvider,
    TimeProvider timeProvider)
    : IRequestHandler<PostPaymentCommand, Result>
{
    public async Task<Result> Handle(PostPaymentCommand cmd, CancellationToken cancellationToken)
    {
        var paymentValidationResult = await ValidatePayment(
            cmd.TenantId,
            cmd.PaymentId,
            cancellationToken);

        if (paymentValidationResult.IsFailure)
            return paymentValidationResult;

        if (paymentValidationResult.Value == PaymentLifecycleStatus.Posted)
            return Result.Success();

        var issueTimeResult = await GetTenantIssueTimeAsync(
            cmd.TenantId,
            cancellationToken);

        if (issueTimeResult.IsFailure)
            return issueTimeResult;

        var paymentDate = issueTimeResult.Value.PaymentDate;
        var postedAtUtc = issueTimeResult.Value.PostedAtUtc;

        var result = await unitOfWork.ExecuteInTransactionAsync(
        async ct =>
        {
            var payment = await paymentsRepository.GetPaymentWithLockAsync(
                cmd.TenantId,
                cmd.PaymentId,
                ct);

            if (payment is null)
                return Result.Failure(ApplicationErrors.PaymentNotFound);

            if (payment.Status == PaymentLifecycleStatus.Posted)
                return Result.Success();

            if (payment.Status != PaymentLifecycleStatus.Draft)
                return Result.Failure(ApplicationErrors.PaymentCannotBePosted);

            var paymentNumber = await paymentNumbersRepository.AllocateNextWithLockAsync(
                cmd.TenantId,
                FiscalYear.Create(paymentDate.Year),
                ct);

            payment.Post(PaymentNumber.Create(paymentNumber), paymentDate, cmd.PostedBy, postedAtUtc);

            return await unitOfWork.SaveChangesAsync(ct);
        },
        cancellationToken);

        if (result.IsFailure && result.Error == ApplicationErrors.ConcurrencyConflict)
        {
            unitOfWork.ClearTrackedChanges();

            var currentPayment = await paymentsRepository.GetPaymentByIdAsync(
                cmd.TenantId,
                cmd.PaymentId,
                cancellationToken);

            if (currentPayment?.Status == PaymentLifecycleStatus.Posted)
                return Result.Success();
        }

        return result;
    }

    private async Task<Result<PaymentLifecycleStatus>> ValidatePayment(Guid tenantId, Guid paymentId, CancellationToken cancellationToken)
    {
        var currentPayment = await paymentsRepository.GetPaymentByIdAsync(
            tenantId,
            paymentId,
            cancellationToken);

        if (currentPayment is null)
            return Result<PaymentLifecycleStatus>.Failure(ApplicationErrors.PaymentNotFound);

        if (currentPayment.Status is not (PaymentLifecycleStatus.Draft or PaymentLifecycleStatus.Posted))
            return Result<PaymentLifecycleStatus>.Failure(ApplicationErrors.PaymentCannotBePosted);

        return Result<PaymentLifecycleStatus>.Success(currentPayment.Status);
    }

    private async Task<Result<(DateOnly PaymentDate, DateTimeOffset PostedAtUtc)>> GetTenantIssueTimeAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var tenantTimeZoneId = await tenantTimeZoneProvider.GetIanaTimeZoneIdAsync(
            tenantId,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(tenantTimeZoneId))
        {
            return Result<(DateOnly PaymentDate, DateTimeOffset PostedAtUtc)>.Failure(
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
                return Result<(DateOnly PaymentDate, DateTimeOffset PostedAtUtc)>.Failure(
                    ApplicationErrors.TenantTimeZoneUnavailable);
            }
        }
        catch (Exception exception) when (
            exception is TimeZoneNotFoundException or
                InvalidTimeZoneException or
                ArgumentException or
                System.Security.SecurityException)
        {
            return Result<(DateOnly PaymentDate, DateTimeOffset PostedAtUtc)>.Failure(
                ApplicationErrors.TenantTimeZoneUnavailable);
        }

        var postedAtUtc = timeProvider.GetUtcNow();
        DateTimeOffset tenantLocalNow;
        try
        {
            tenantLocalNow = TimeZoneInfo.ConvertTime(postedAtUtc, tenantTimeZone);
        }
        catch (Exception exception) when (
            exception is InvalidTimeZoneException or
                ArgumentException or
                System.Security.SecurityException)
        {
            return Result<(DateOnly PaymentDate, DateTimeOffset PostedAtUtc)>.Failure(
                ApplicationErrors.TenantTimeZoneUnavailable);
        }

        if (tenantLocalNow == DateTimeOffset.MinValue ||
            tenantLocalNow == DateTimeOffset.MaxValue)
        {
            return Result<(DateOnly PaymentDate, DateTimeOffset PostedAtUtc)>.Failure(
                ApplicationErrors.TenantTimeZoneUnavailable);
        }

        var paymentDate = DateOnly.FromDateTime(tenantLocalNow.DateTime);

        return Result<(DateOnly PaymentDate, DateTimeOffset PostedAtUtc)>.Success(
            (paymentDate, postedAtUtc));
    }
}
