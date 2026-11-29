using FluentAssertions;
using InvoiceFlow.Payments.Application;
using InvoiceFlow.Payments.Domain;
using Moq;
using Xunit;

namespace InvoiceFlow.Payments.Application.UnitTests;

public sealed class GetPaymentByNumberQueryHandlerTests
{
    [Fact]
    public async Task Returns_payment_when_found()
    {
        var payment = PaymentMapperTests.CreatePayment();
        var paymentNumber = PaymentNumber.Create("PAY-001");
        payment.Post(paymentNumber, new DateOnly(2025, 1, 1), Guid.CreateVersion7(), DateTimeOffset.Parse("2025-01-02T00:00:00Z"));
        var repository = new Mock<IPaymentsRepository>();
        repository.Setup(x => x.GetPostedPaymentByNumberAsync(payment.TenantId, paymentNumber, CancellationToken.None))
            .ReturnsAsync(payment);

        var result = await new GetPaymentByNumberQueryHandler(repository.Object)
            .Handle(new GetPaymentByNumberQuery(payment.TenantId, paymentNumber.Value), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(payment.Id);
        result.Value.Number.Should().Be(paymentNumber.Value);
        repository.Verify(x => x.GetPostedPaymentByNumberAsync(payment.TenantId, paymentNumber, CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Returns_not_found_when_missing()
    {
        var tenantId = Guid.CreateVersion7();
        var paymentNumber = PaymentNumber.Create("PAY-404");
        var repository = new Mock<IPaymentsRepository>();
        repository.Setup(x => x.GetPostedPaymentByNumberAsync(tenantId, paymentNumber, CancellationToken.None))
            .ReturnsAsync((Payment?)null);

        var result = await new GetPaymentByNumberQueryHandler(repository.Object)
            .Handle(new GetPaymentByNumberQuery(tenantId, paymentNumber.Value), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(ApplicationErrors.PaymentNotFound);
        repository.Verify(x => x.GetPostedPaymentByNumberAsync(tenantId, paymentNumber, CancellationToken.None), Times.Once);
    }
}
