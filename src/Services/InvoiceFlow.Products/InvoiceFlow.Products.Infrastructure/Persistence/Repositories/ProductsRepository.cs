using InvoiceFlow.Products.Application;
using InvoiceFlow.Products.Domain;
using Microsoft.EntityFrameworkCore;

namespace InvoiceFlow.Products.Infrastructure;

internal class ProductsRepository(ProductsDbContext dbContext) : IProductsRepository
{
    public async Task<List<Product>> GetAllProductsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Products.AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetProductByIdAsync(Guid tenantId, Guid productId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Products.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == productId,
            cancellationToken);
    }

    public async Task<Product?> GetActiveProductByCodeAsync(Guid tenantId, ProductCode productCode, CancellationToken cancellationToken = default)
    {
        return await dbContext.Products.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId
            && c.Code == productCode
            && c.IsActive == true,
            cancellationToken);
    }
}
