using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Payments.Application;

public sealed record GetPaymentByNumberQuery(
    Guid TenantId,
    string PaymentNumber)
    : IRequest<Result<PaymentDto>>;
