using FluentAssertions;
using InvoiceFlow.Products.Application.Features;
using InvoiceFlow.Products.Domain;
using Moq;
using Xunit;

namespace InvoiceFlow.Products.Application.UnitTests.Features.Queries;

public sealed class GetProductByCodeQueryHandlerTests
{
    [Fact]
    public async Task Handle_ShouldReturnProductDto_WhenProductExists()
    {
        var tenantId = Guid.NewGuid();
        const string productCode = "PROD-001";
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        var product = CreateProduct(tenantId);
        var repository = new Mock<IProductsRepository>();

        repository
            .Setup(x => x.GetActiveProductByCodeAsync(
                tenantId,
                ProductCode.Create(productCode),
                cancellationToken))
            .ReturnsAsync(product);

        var handler = new GetProductByCodeQueryHandler(repository.Object);
        var query = new GetProductByCodeQuery(tenantId, productCode);

        var result = await handler.Handle(query, cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.TenantId.Should().Be(tenantId);
        result.Value.ProductCode.Should().Be(productCode);
        result.Value.ProductName.Should().Be("Product name");

        repository.Verify(x => x.GetActiveProductByCodeAsync(
            tenantId,
            ProductCode.Create(productCode),
            cancellationToken), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenProductDoesNotExist()
    {
        var tenantId = Guid.NewGuid();
        const string productCode = "PROD-001";
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        var repository = new Mock<IProductsRepository>();

        repository
            .Setup(x => x.GetActiveProductByCodeAsync(
                tenantId,
                ProductCode.Create(productCode),
                cancellationToken))
            .ReturnsAsync((Product?)null);

        var handler = new GetProductByCodeQueryHandler(repository.Object);
        var query = new GetProductByCodeQuery(tenantId, productCode);

        var result = await handler.Handle(query, cancellationToken);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(ApplicationErrors.ProductNotFound);

        repository.Verify(x => x.GetActiveProductByCodeAsync(
            tenantId,
            ProductCode.Create(productCode),
            cancellationToken), Times.Once);
    }

    private static Product CreateProduct(Guid tenantId)
    {
        return Product.Create(
            tenantId,
            Guid.NewGuid(),
            ProductCode.Create("PROD-001"),
            ProductName.Create("Product name"),
            ProductDescription.Create("Product description"),
            Enum.GetValues<UnitOfMeasure>()[0],
            Money.Create(12.34m, CurrencyCode.Create("USD")),
            Percentage.Create(20m),
            new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    }
}
