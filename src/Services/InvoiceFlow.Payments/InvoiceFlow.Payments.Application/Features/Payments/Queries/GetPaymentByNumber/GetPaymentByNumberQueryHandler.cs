using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Payments.Domain;
using MediatR;

namespace InvoiceFlow.Payments.Application;

internal sealed class GetPaymentByNumberQueryHandler(IPaymentsRepository paymentsRepository)
    : IRequestHandler<GetPaymentByNumberQuery, Result<PaymentDto>>
{
    public async Task<Result<PaymentDto>> Handle(GetPaymentByNumberQuery qry, CancellationToken cancellationToken)
    {
        var paymentNumber = PaymentNumber.Create(qry.PaymentNumber);
        var payment = await paymentsRepository.GetPostedPaymentByNumberAsync(qry.TenantId, paymentNumber, cancellationToken);

        if (payment == null)
            return Result<PaymentDto>.Failure(ApplicationErrors.PaymentNotFound);

        return Result<PaymentDto>.Success(payment.ToDto());
    }
}
