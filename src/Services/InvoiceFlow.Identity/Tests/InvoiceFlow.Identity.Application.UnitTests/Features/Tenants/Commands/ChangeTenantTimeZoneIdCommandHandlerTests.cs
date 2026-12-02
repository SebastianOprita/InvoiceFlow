using FluentAssertions;
using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Identity.Domain;
using Moq;
using Xunit;

namespace InvoiceFlow.Identity.Application.UnitTests.Features.Tenants;

public sealed class ChangeTenantTimeZoneIdCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2025, 1, 2, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantsRepository> _tenantsRepository = new();
    private readonly Mock<TimeProvider> _timeProvider = new();
    private readonly ChangeTenantTimeZoneIdCommandHandler _sut;

    public ChangeTenantTimeZoneIdCommandHandlerTests()
    {
        _timeProvider.Setup(x => x.GetUtcNow()).Returns(Now);
        _sut = new ChangeTenantTimeZoneIdCommandHandler(
            _unitOfWork.Object,
            _tenantsRepository.Object,
            _timeProvider.Object);
    }

    [Fact]
    public async Task Handle_WhenTenantDoesNotExist_ReturnsNotFoundWithoutSaving()
    {
        var tenantId = Guid.CreateVersion7();
        var cancellationToken = TestContext.Current.CancellationToken;

        _tenantsRepository
            .Setup(x => x.GetTrackedTenantByIdAsync(tenantId, cancellationToken))
            .ReturnsAsync((Tenant?)null);

        var result = await _sut.Handle(
            new ChangeTenantTimeZoneIdCommand(tenantId, "Europe/London"),
            cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(ApplicationErrors.TenantNotFound);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenTenantExists_ChangesTimeZoneSavesAndReturnsDto()
    {
        var tenantId = Guid.CreateVersion7();
        var tenant = CreateTenant(tenantId);
        var cancellationToken = TestContext.Current.CancellationToken;

        _tenantsRepository
            .Setup(x => x.GetTrackedTenantByIdAsync(tenantId, cancellationToken))
            .ReturnsAsync(tenant);
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(Result.Success());

        var result = await _sut.Handle(
            new ChangeTenantTimeZoneIdCommand(tenantId, "Europe/London"),
            cancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value!.TimeZoneId.Should().Be("Europe/London");
        result.Value.UpdatedAtUtc.Should().Be(Now);
        tenant.TimeZoneId.Value.Should().Be("Europe/London");
        _unitOfWork.Verify(x => x.SaveChangesAsync(cancellationToken), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenSavingFails_ReturnsFailure()
    {
        var tenantId = Guid.CreateVersion7();
        var tenant = CreateTenant(tenantId);
        var cancellationToken = TestContext.Current.CancellationToken;
        var saveError = ApplicationErrors.ConcurrencyConflict;

        _tenantsRepository
            .Setup(x => x.GetTrackedTenantByIdAsync(tenantId, cancellationToken))
            .ReturnsAsync(tenant);
        _unitOfWork
            .Setup(x => x.SaveChangesAsync(cancellationToken))
            .ReturnsAsync(Result.Failure(saveError));

        var result = await _sut.Handle(
            new ChangeTenantTimeZoneIdCommand(tenantId, "Europe/London"),
            cancellationToken);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(saveError);
    }

    private static Tenant CreateTenant(Guid tenantId)
    {
        return Tenant.Create(
            tenantId,
            TenantName.Create("Test Tenant"),
            TenantSlug.Create("test-tenant"),
            TimeZoneId.Create("Europe/Bucharest"),
            Now.AddDays(-1));
    }
}
