using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Products.Domain;
using MediatR;

namespace InvoiceFlow.Products.Application;

internal sealed class GetProductByCodeQueryHandler(IProductsRepository productsRepository)
    : IRequestHandler<GetProductByCodeQuery, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(GetProductByCodeQuery qry, CancellationToken cancellationToken)
    {
        var productCode = ProductCode.Create(qry.ProductCode);
        var product = await productsRepository.GetActiveProductByCodeAsync(qry.TenantId, productCode, cancellationToken);

        if (product is null)
            return Result<ProductDto>.Failure(ApplicationErrors.ProductNotFound);

        return Result<ProductDto>.Success(product.ToDto());
    }
}
