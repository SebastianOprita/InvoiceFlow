using FluentAssertions;
using InvoiceFlow.Invoices.Domain;
using Moq;
using Xunit;

namespace InvoiceFlow.Invoices.Application.UnitTests;

public sealed class GetInvoiceByNumberQueryHandlerTests
{
    private readonly Mock<IInvoicesRepository> _invoices = new();
    private readonly GetInvoiceByNumberQueryHandler _sut;

    public GetInvoiceByNumberQueryHandlerTests()
    {
        _sut = new GetInvoiceByNumberQueryHandler(_invoices.Object);
    }

    [Fact]
    public async Task Handle_ReturnsInvoiceDto_WhenInvoiceExists()
    {
        var invoice = InvoiceTestData.DraftInvoice();
        invoice.Issue(InvoiceNumber.Create("INV-001"), new DateOnly(2025, 1, 1), InvoiceTestData.Actor, new DateTimeOffset(2025, 1, 1, 10, 0, 0, TimeSpan.Zero));
        var query = new GetInvoiceByNumberQuery(invoice.TenantId, "INV-001");
        _invoices.Setup(x => x.GetIssuedInvoiceByNumberAsync(query.TenantId, InvoiceNumber.Create(query.InvoiceNumber), CancellationToken.None))
            .ReturnsAsync(invoice);

        var result = await _sut.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(invoice.Id);
        result.Value.Number.Should().Be("INV-001");
        result.Value.CustomerCode.Should().Be(invoice.CustomerCode.Value);
        result.Value.Lines.Should().HaveCount(1);
        _invoices.Verify(x => x.GetIssuedInvoiceByNumberAsync(query.TenantId, InvoiceNumber.Create(query.InvoiceNumber), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task Handle_ReturnsNotFound_WhenInvoiceDoesNotExist()
    {
        var query = new GetInvoiceByNumberQuery(InvoiceTestData.TenantId, "INV-404");
        _invoices.Setup(x => x.GetIssuedInvoiceByNumberAsync(query.TenantId, InvoiceNumber.Create(query.InvoiceNumber), CancellationToken.None))
            .ReturnsAsync((Invoice?)null);

        var result = await _sut.Handle(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(ApplicationErrors.InvoiceNotFound);
        _invoices.Verify(x => x.GetIssuedInvoiceByNumberAsync(query.TenantId, InvoiceNumber.Create(query.InvoiceNumber), CancellationToken.None), Times.Once);
    }
}
