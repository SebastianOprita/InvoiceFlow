using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Invoices.Application;

public sealed record GetInvoiceByNumberQuery(
    Guid TenantId,
    string InvoiceNumber)
    : IRequest<Result<InvoiceDto>>;
