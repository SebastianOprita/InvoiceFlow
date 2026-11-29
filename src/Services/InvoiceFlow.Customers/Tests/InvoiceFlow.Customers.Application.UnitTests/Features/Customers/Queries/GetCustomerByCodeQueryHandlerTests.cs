using FluentAssertions;
using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Customers.Domain;
using Moq;
using Xunit;

namespace InvoiceFlow.Customers.Application.UnitTests.Features.Customers.Queries;

public sealed class GetCustomerByCodeQueryHandlerTests
{
    private readonly Mock<ISystemDateTimeProvider> _mockDateTimeProvider = new();
    private readonly Guid _tenantId = Guid.CreateVersion7();
    private readonly Mock<ICustomersRepository> _mockRepository = new();
    private readonly GetCustomerByCodeQueryHandler _handler;

    public GetCustomerByCodeQueryHandlerTests()
    {
        _mockDateTimeProvider.Setup(x => x.GetUtcNow())
            .Returns(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        _handler = new GetCustomerByCodeQueryHandler(_mockRepository.Object);
    }

    [Fact]
    public async Task Handle_WithExistingCustomerCode_ShouldReturnCustomerDto()
    {
        var customerId = Guid.CreateVersion7();
        const string customerCode = "CustomerCode";
        const string name = "CustomerName";
        var customer = TestConstants.Customer(_tenantId, customerId, name, _mockDateTimeProvider.Object.GetUtcNow());
        _mockRepository.Setup(x => x.GetActiveCustomerByCodeAsync(_tenantId, CustomerCode.Create(customerCode), CancellationToken.None))
            .ReturnsAsync(customer);

        var result = await _handler.Handle(new GetCustomerByCodeQuery(_tenantId, customerCode), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.Id.Should().Be(customerId);
        result.Value.Name.Should().Be(name);
        _mockRepository.Verify(x => x.GetActiveCustomerByCodeAsync(_tenantId, CustomerCode.Create(customerCode), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Handle_WithUnknownCustomerCode_ShouldReturnCustomerNotFound()
    {
        const string customerCode = "UnknownCode";
        _mockRepository.Setup(x => x.GetActiveCustomerByCodeAsync(_tenantId, CustomerCode.Create(customerCode), CancellationToken.None))
            .ReturnsAsync((Customer?)null);

        var result = await _handler.Handle(new GetCustomerByCodeQuery(_tenantId, customerCode), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNull();
        result.Error.Code.Should().Be(ApplicationErrors.CustomerNotFound.Code);
        _mockRepository.Verify(x => x.GetActiveCustomerByCodeAsync(_tenantId, CustomerCode.Create(customerCode), CancellationToken.None), Times.Once);
    }
}
