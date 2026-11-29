using InvoiceFlow.Products.Domain;

namespace InvoiceFlow.Products.Application;

public interface IProductsRepository
{
    public Task<List<Product>> GetAllProductsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    public Task<Product?> GetProductByIdAsync(Guid tenantId, Guid productId, CancellationToken cancellationToken = default);
    public Task<Product?> GetActiveProductByCodeAsync(Guid tenantId, ProductCode productCode, CancellationToken cancellationToken = default);
}
