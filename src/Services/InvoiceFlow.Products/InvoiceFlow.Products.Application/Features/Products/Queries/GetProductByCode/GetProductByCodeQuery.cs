using InvoiceFlow.BuildingBlocks.Application;
using MediatR;

namespace InvoiceFlow.Products.Application;

public sealed record GetProductByCodeQuery(
    Guid TenantId,
    string ProductCode)
    : IRequest<Result<ProductDto>>;
