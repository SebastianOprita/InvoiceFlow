using FluentAssertions;
using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Invoices.Domain;
using Moq;
using Xunit;

namespace InvoiceFlow.Invoices.Application.UnitTests;

public sealed class IssueInvoiceCommandHandlerTests
{
    private readonly Mock<IInvoicesRepository> _invoices = new();
    private readonly Mock<IInvoiceNumbersRepository> _numbers = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ITenantTimeZoneProvider> _tenantTimeZoneProvider = new();
    private readonly Mock<TimeProvider> _clock = new();
    private readonly IssueInvoiceCommandHandler _sut;

    public IssueInvoiceCommandHandlerTests()
    {
        _clock.Setup(x => x.GetUtcNow()).Returns(new DateTimeOffset(2025, 1, 2, 10, 0, 0, TimeSpan.Zero));
        _tenantTimeZoneProvider
            .Setup(x => x.GetIanaTimeZoneIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Europe/Bucharest");
        _unitOfWork.Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<Result>>>(), It.IsAny<CancellationToken>(), It.IsAny<System.Data.IsolationLevel>()))
            .Returns((Func<CancellationToken, Task<Result>> action, CancellationToken ct, System.Data.IsolationLevel _) => action(ct));
        _sut = new(
            _invoices.Object,
            _numbers.Object,
            _unitOfWork.Object,
            _tenantTimeZoneProvider.Object,
            _clock.Object);
    }

    [Fact]
    public async Task Handle_ReturnsNotFound_WhenInvoiceDoesNotExist()
    {
        var cmd = new IssueInvoiceCommand(InvoiceTestData.TenantId, InvoiceTestData.Actor, Guid.CreateVersion7());
        _tenantTimeZoneProvider
            .Setup(x => x.GetIanaTimeZoneIdAsync(cmd.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Not/A_TimeZone");

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.Error.Should().Be(ApplicationErrors.InvoiceNotFound);
        _tenantTimeZoneProvider.Verify(
            x => x.GetIanaTimeZoneIdAsync(cmd.TenantId, It.IsAny<CancellationToken>()),
            Times.Never);
        _invoices.Verify(
            x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>()),
            Times.Never);
        _numbers.Verify(x => x.AllocateNextWithLockAsync(It.IsAny<Guid>(), It.IsAny<FiscalYear>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ReturnsSuccessWithoutSaving_WhenAlreadyIssued()
    {
        var invoice = InvoiceTestData.DraftInvoice();
        invoice.Issue(InvoiceNumber.Create("2025-0001"), new DateOnly(2025, 1, 2), InvoiceTestData.Actor, _clock.Object.GetUtcNow());
        var cmd = new IssueInvoiceCommand(invoice.TenantId, InvoiceTestData.Actor, invoice.Id);
        _invoices.Setup(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _tenantTimeZoneProvider
            .Setup(x => x.GetIanaTimeZoneIdAsync(cmd.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Not/A_TimeZone");

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _tenantTimeZoneProvider.Verify(
            x => x.GetIanaTimeZoneIdAsync(cmd.TenantId, It.IsAny<CancellationToken>()),
            Times.Never);
        _invoices.Verify(
            x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>()),
            Times.Never);
        _numbers.Verify(x => x.AllocateNextWithLockAsync(It.IsAny<Guid>(), It.IsAny<FiscalYear>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_IssuesDraftAndSaves()
    {
        var invoice = InvoiceTestData.DraftInvoice();
        var cmd = new IssueInvoiceCommand(invoice.TenantId, InvoiceTestData.Actor, invoice.Id);
        _invoices.Setup(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _invoices.Setup(x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _numbers.Setup(x => x.AllocateNextWithLockAsync(cmd.TenantId, FiscalYear.Create(2025), It.IsAny<CancellationToken>())).ReturnsAsync("2025-0001");
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        invoice.Status.Should().Be(InvoiceStatus.Issued);
        invoice.IssuedBy.Should().Be(cmd.IssuedBy);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UsesTenantLocalDateAndFiscalYear_WhenUtcDateIsPreviousYear()
    {
        var issuedAtUtc = new DateTimeOffset(2025, 12, 31, 22, 30, 0, TimeSpan.Zero);
        _clock.Setup(x => x.GetUtcNow()).Returns(issuedAtUtc);

        var invoice = InvoiceTestData.DraftInvoice();
        var cmd = new IssueInvoiceCommand(invoice.TenantId, InvoiceTestData.Actor, invoice.Id);
        _invoices.Setup(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _invoices.Setup(x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _numbers.Setup(x => x.AllocateNextWithLockAsync(cmd.TenantId, FiscalYear.Create(2026), It.IsAny<CancellationToken>())).ReturnsAsync("INV-2026-000001");
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        invoice.IssueDate.Should().Be(new DateOnly(2026, 1, 1));
        invoice.Number!.Value.Should().Be("INV-2026-000001");
        invoice.IssuedAtUtc.Should().Be(issuedAtUtc);
        invoice.IssuedBy.Should().Be(cmd.IssuedBy);
        invoice.UpdatedAtUtc.Should().Be(new DateTimeOffset(2025, 1, 1, 10, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Not/A_TimeZone")]
    public async Task Handle_ReturnsTenantTimeZoneUnavailable_WhenTenantTimeZoneCannotBeResolved(string timeZoneId)
    {
        var invoice = InvoiceTestData.DraftInvoice();
        var cmd = new IssueInvoiceCommand(invoice.TenantId, InvoiceTestData.Actor, invoice.Id);
        _invoices.Setup(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _tenantTimeZoneProvider
            .Setup(x => x.GetIanaTimeZoneIdAsync(cmd.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(timeZoneId);

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.Error.Should().Be(ApplicationErrors.TenantTimeZoneUnavailable);
        _invoices.Verify(
            x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>()),
            Times.Never);
        _numbers.Verify(x => x.AllocateNextWithLockAsync(It.IsAny<Guid>(), It.IsAny<FiscalYear>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ReturnsTenantTimeZoneUnavailable_WhenLocalConversionCannotBeRepresented()
    {
        _clock.Setup(x => x.GetUtcNow()).Returns(DateTimeOffset.MinValue);
        var invoice = InvoiceTestData.DraftInvoice();
        var cmd = new IssueInvoiceCommand(invoice.TenantId, InvoiceTestData.Actor, invoice.Id);
        _invoices.Setup(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.Error.Should().Be(ApplicationErrors.TenantTimeZoneUnavailable);
        _invoices.Verify(
            x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>()),
            Times.Never);
        _numbers.Verify(x => x.AllocateNextWithLockAsync(It.IsAny<Guid>(), It.IsAny<FiscalYear>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ReturnsNotFound_WhenInvoiceDisappearsAfterPreRead()
    {
        var invoice = InvoiceTestData.DraftInvoice();
        var cmd = new IssueInvoiceCommand(invoice.TenantId, InvoiceTestData.Actor, invoice.Id);
        _invoices.Setup(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _invoices.Setup(x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync((Invoice?)null);

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.Error.Should().Be(ApplicationErrors.InvoiceNotFound);
        _numbers.Verify(x => x.AllocateNextWithLockAsync(It.IsAny<Guid>(), It.IsAny<FiscalYear>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ReturnsSuccessAfterConcurrencyConflict_WhenAnotherRequestIssuedInvoice()
    {
        var draft = InvoiceTestData.DraftInvoice();
        var issued = InvoiceTestData.DraftInvoice();
        issued.Issue(InvoiceNumber.Create("2025-0001"), new DateOnly(2025, 1, 2), InvoiceTestData.Actor, _clock.Object.GetUtcNow());
        var cmd = new IssueInvoiceCommand(draft.TenantId, InvoiceTestData.Actor, draft.Id);
        _invoices.SetupSequence(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(draft)
            .ReturnsAsync(issued);
        _invoices.SetupSequence(x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(draft);
        _numbers.Setup(x => x.AllocateNextWithLockAsync(cmd.TenantId, FiscalYear.Create(2025), It.IsAny<CancellationToken>())).ReturnsAsync("2025-0002");
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result.Failure(ApplicationErrors.ConcurrencyConflict));

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.Verify(x => x.ClearTrackedChanges(), Times.Once);
    }

    [Fact]
    public async Task Handle_PreservesConcurrencyConflict_WhenReloadedInvoiceIsNotIssued()
    {
        var invoice = InvoiceTestData.DraftInvoice();
        var cmd = new IssueInvoiceCommand(invoice.TenantId, InvoiceTestData.Actor, invoice.Id);
        _invoices.Setup(x => x.GetInvoiceWithLockAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(invoice);
        _invoices.Setup(x => x.GetInvoiceByIdAsync(cmd.TenantId, cmd.InvoiceId, It.IsAny<CancellationToken>())).ReturnsAsync(InvoiceTestData.DraftInvoice());
        _numbers.Setup(x => x.AllocateNextWithLockAsync(cmd.TenantId, FiscalYear.Create(2025), It.IsAny<CancellationToken>())).ReturnsAsync("2025-0001");
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Result.Failure(ApplicationErrors.ConcurrencyConflict));

        var result = await _sut.Handle(cmd, CancellationToken.None);

        result.Error.Should().Be(ApplicationErrors.ConcurrencyConflict);
    }
}
