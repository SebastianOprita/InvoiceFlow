using FluentAssertions;
using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Identity.Domain;
using Moq;
using Xunit;

namespace InvoiceFlow.Identity.Application.UnitTests.Features.TenantContext;

public sealed class GetTenantContextQueryHandlerTests
{
    private readonly Mock<ITenantsRepository> _tenantsRepositoryMock = new();
    private readonly GetTenantContextQueryHandler _sut;

    public GetTenantContextQueryHandlerTests()
    {
        _sut = new GetTenantContextQueryHandler(_tenantsRepositoryMock.Object);
    }

    [Fact]
    public async Task Handle_WhenTenantExists_ShouldReturnSuccessResultWithTenantContext()
    {
        var tenantId = Guid.CreateVersion7();
        var tenant = Tenant.Create(
            tenantId,
            TenantName.Create("tenant1"),
            TenantSlug.Create("tenant1"),
            TimeZoneId.Create("Europe/Bucharest"),
            new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var query = new GetTenantContextQuery(tenantId);

        _tenantsRepositoryMock
            .Setup(x => x.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);

        var result = await _sut.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new GetTenantContextQueryResponse(tenantId, "Europe/Bucharest"));
        _tenantsRepositoryMock.Verify(
            x => x.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTenantDoesNotExist_ShouldReturnNotFoundFailure()
    {
        var tenantId = Guid.CreateVersion7();
        var query = new GetTenantContextQuery(tenantId);

        _tenantsRepositoryMock
            .Setup(x => x.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tenant?)null);

        var result = await _sut.Handle(query, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeEquivalentTo(new ApplicationError(
            ApplicationErrorType.NotFound,
            ApplicationErrors.TenantNotFound.Code,
            ApplicationErrors.TenantNotFound.Message));
        _tenantsRepositoryMock.Verify(
            x => x.GetTenantByIdAsync(tenantId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
