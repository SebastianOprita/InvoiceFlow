using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Customers.Application;

public sealed record GetCustomerByCodeQuery(
    Guid TenantId,
    string CustomerCode)
    : IRequest<Result<CustomerDto>>;
