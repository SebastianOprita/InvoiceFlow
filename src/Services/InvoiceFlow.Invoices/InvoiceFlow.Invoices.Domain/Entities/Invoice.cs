using InvoiceFlow.BuildingBlocks.Domain;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceFlow.Invoices.Domain;

public sealed class Invoice
{
    private readonly List<InvoiceLine> _lines = [];

    public Guid TenantId { get; private set; }
    public Guid Id { get; private set; }
    public InvoiceNumber? Number { get; private set; }
    public Guid CustomerId { get; private set; }
    public CustomerCode CustomerCode { get; private set; }
    public CustomerName CustomerName { get; private set; }
    public CustomerEmail? CustomerEmail { get; private set; }
    public PhoneNumber? CustomerPhone { get; private set; }
    public TaxNumber? CustomerTaxNumber { get; private set; }
    public RegistrationNumber CustomerRegistrationNumber { get; private set; }
    public AddressLine1 CustomerAddressLine1 { get; private set; }
    public AddressLine2? CustomerAddressLine2 { get; private set; }
    public City CustomerCity { get; private set; }
    public State? CustomerState { get; private set; }
    public Country CustomerCountry { get; private set; }
    public PostalCode CustomerPostalCode { get; private set; }
    public CurrencyCode CurrencyCode { get; private set; }
    public PaymentTermDays PaymentTermDays { get; private set; }
    public DateOnly? IssueDate { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public Money DiscountAmount { get; private set; }
    public Money NetAmount { get; private set; }
    public Money TaxAmount { get; private set; }
    public Money GrossAmount { get; private set; }
    public InvoiceNotes? Notes { get; private set; }
    public Guid? IssuedBy { get; private set; }
    public DateTimeOffset? IssuedAtUtc { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid? UpdatedBy { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }


    public IReadOnlyCollection<InvoiceLine> Lines => _lines.AsReadOnly();

#pragma warning disable CS8618
    private Invoice() { }
#pragma warning restore CS8618

    private Invoice(
        Guid tenantId,
        Guid id,
        InvoiceCustomerSnapshot customer,
        InvoiceNotes? notes,
        Guid createdBy,
        DateTimeOffset createdAtUtc)
    {
        TenantId = tenantId;
        Id = id;
        Number = null;

        CopyCustomerSnapshot(customer);

        CurrencyCode = customer.CurrencyCode;
        PaymentTermDays = customer.PaymentTermDays;
        Notes = notes;

        Status = InvoiceStatus.Draft;

        DiscountAmount = Money.Zero(customer.CurrencyCode);
        NetAmount = Money.Zero(customer.CurrencyCode);
        TaxAmount = Money.Zero(customer.CurrencyCode);
        GrossAmount = Money.Zero(customer.CurrencyCode);

        CreatedBy = createdBy;
        CreatedAtUtc = createdAtUtc;
    }

    public static Invoice Create(
        Guid tenantId,
        Guid id,
        InvoiceCustomerSnapshot customer,
        InvoiceNotes? notes,
        Guid createdBy,
        DateTimeOffset createdAtUtc)
    {
        ValidateTenantId(tenantId);
        ValidateId(id);

        if (createdAtUtc == default)
            throw new DomainException(DomainErrors.CreatedAtUtcRequired);

        if (createdBy == Guid.Empty)
            throw new DomainException(DomainErrors.CreatedByRequired);

        if (customer.CustomerTenantId != tenantId)
            throw new DomainException(DomainErrors.TenantMismatch);

        if (!customer.IsActive)
            throw new DomainException(DomainErrors.CustomerInactive);

        return new Invoice(
            tenantId,
            id,
            customer,
            notes,
            createdBy,
            createdAtUtc.ToUniversalTime());
    }

    // Header
    // -----------------------------------------------------------------

    public void ChangeCustomer(
        InvoiceCustomerSnapshot customer,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);

        if (customer.CustomerTenantId != TenantId)
            throw new DomainException(DomainErrors.TenantMismatch);

        if (!customer.IsActive)
            throw new DomainException(DomainErrors.CustomerInactive);

        CopyCustomerSnapshot(customer);

        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public void ChangePaymentTerms(
        PaymentTermDays paymentTermDays,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);

        PaymentTermDays = paymentTermDays;

        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public void ChangeCurrency(
        CurrencyCode currencyCode,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);

        if (_lines.Count > 0)
            throw new DomainException(DomainErrors.CurrencyHasLines);

        if (CurrencyCode == currencyCode)
            return;

        CurrencyCode = currencyCode;

        DiscountAmount = Money.Zero(currencyCode);
        NetAmount = Money.Zero(currencyCode);
        TaxAmount = Money.Zero(currencyCode);
        GrossAmount = Money.Zero(currencyCode);

        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public void ChangeNotes(
        InvoiceNotes? notes,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);

        if (Notes == notes)
            return;

        Notes = notes;

        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    // Manual invoice lines
    // -----------------------------------------------------------------

    public InvoiceLine AddManualLine(
        Guid lineId,
        InvoiceLineDescription description,
        Quantity quantity,
        UnitOfMeasure unitOfMeasure,
        Money unitPrice,
        Percentage discountRate,
        Percentage taxRate,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);
        EnsureUniqueLineId(lineId);
        EnsureCurrencyMatches(unitPrice);

        var line = InvoiceLine.Create(
            TenantId,
            lineId,
            Id,
            GetNextPosition(),
            description,
            quantity,
            unitOfMeasure,
            unitPrice,
            discountRate,
            taxRate);

        _lines.Add(line);

        RecalculateTotals();
        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();

        return line;
    }

    // Product-backed invoice lines
    // -----------------------------------------------------------------

    public InvoiceLine AddProductLine(
        Guid lineId,
        InvoiceProductSnapshot product,
        Quantity quantity,
        Percentage discountRate,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);
        EnsureUniqueLineId(lineId);

        if (product.ProductTenantId != TenantId)
            throw new DomainException(DomainErrors.TenantMismatch);

        if (!product.IsActive)
            throw new DomainException(DomainErrors.ProductInactive);

        EnsureCurrencyMatches(product.UnitPrice);

        var line = InvoiceLine.Create(
            TenantId,
            lineId,
            Id,
            GetNextPosition(),
            product,
            quantity,
            discountRate);

        _lines.Add(line);

        RecalculateTotals();
        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();

        return line;
    }

    // Line updates
    // -----------------------------------------------------------------

    public void UpdateLine(
        Guid lineId,
        InvoiceLineDescription description,
        Quantity quantity,
        UnitOfMeasure unitOfMeasure,
        Money unitPrice,
        Percentage discountRate,
        Percentage taxRate,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);
        EnsureCurrencyMatches(unitPrice);

        var line = GetLine(lineId);

        line.Update(
            description,
            quantity,
            unitOfMeasure,
            unitPrice,
            discountRate,
            taxRate);

        RecalculateTotals();
        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public void ReplaceLineProduct(
        Guid lineId,
        InvoiceProductSnapshot product,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);

        if (product.ProductTenantId != TenantId)
            throw new DomainException(DomainErrors.TenantMismatch);

        if (!product.IsActive)
            throw new DomainException(DomainErrors.ProductInactive);

        EnsureCurrencyMatches(product.UnitPrice);

        var line = GetLine(lineId);

        line.ReplaceProduct(product);

        RecalculateTotals();
        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public void RemoveLine(
        Guid lineId,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);

        var line = GetLine(lineId);

        _lines.Remove(line);

        ReorderLines();
        RecalculateTotals();
        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public void MoveLine(
        Guid lineId,
        int newPosition,
        Guid updatedBy,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        ValidateUpdatedBy(updatedBy);
        ValidateUpdatedAtUtc(updatedAtUtc);

        if (newPosition <= 0 || newPosition > _lines.Count)
            throw new DomainException(DomainErrors.PositionInvalid);

        var line = GetLine(lineId);
        var currentPosition = line.Position;

        if (currentPosition == newPosition)
            return;

        _lines.Remove(line);
        _lines.Insert(newPosition - 1, line);

        ReorderLines();
        UpdatedBy = updatedBy;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    // Lifecycle
    // -----------------------------------------------------------------

    public void Issue(InvoiceNumber number, DateOnly issueDate, Guid issuedBy, DateTimeOffset issuedAtUtc)
    {
        EnsureDraft();
        ValidateIssuedBy(issuedBy);

        if (issuedAtUtc == default)
            throw new DomainException(DomainErrors.IssuedAtUtcRequired);

        if (_lines.Count == 0)
            throw new DomainException(DomainErrors.NoLines);

        if (GrossAmount.Amount <= 0m)
            throw new DomainException(DomainErrors.GrossAmountZero);

        var dueDate = issueDate.AddDays(PaymentTermDays.Value);
        ValidateDates(issueDate, dueDate);

        Number = number;
        Status = InvoiceStatus.Issued;
        IssuedBy = issuedBy;
        IssuedAtUtc = issuedAtUtc.ToUniversalTime();
        
        IssueDate = issueDate;
        DueDate = dueDate;
    }

    // Internal helpers
    // -----------------------------------------------------------------

    [MemberNotNull(
        nameof(CustomerCode),
        nameof(CustomerName),
        nameof(CustomerRegistrationNumber),
        nameof(CustomerAddressLine1),
        nameof(CustomerCity),
        nameof(CustomerCountry),
        nameof(CustomerPostalCode))]
    private void CopyCustomerSnapshot(InvoiceCustomerSnapshot customer)
    {
        CustomerId = customer.CustomerId;

        CustomerCode = customer.CustomerCode;
        CustomerName = customer.CustomerName;
        CustomerEmail = customer.CustomerEmail;
        CustomerPhone = customer.CustomerPhone;
        CustomerTaxNumber = customer.CustomerTaxNumber;
        CustomerRegistrationNumber = customer.CustomerRegistrationNumber;

        CustomerAddressLine1 = customer.CustomerAddressLine1;
        CustomerAddressLine2 = customer.CustomerAddressLine2;
        CustomerCity = customer.CustomerCity;
        CustomerState = customer.CustomerState;
        CustomerCountry = customer.CustomerCountry;
        CustomerPostalCode = customer.CustomerPostalCode;
    }

    private void RecalculateTotals()
    {
        DiscountAmount = Money.Create(_lines.Sum(x => x.DiscountAmount.Amount), CurrencyCode);
        NetAmount = Money.Create(_lines.Sum(x => x.NetAmount.Amount), CurrencyCode);
        TaxAmount = Money.Create(_lines.Sum(x => x.TaxAmount.Amount), CurrencyCode);
        GrossAmount = Money.Create(_lines.Sum(x => x.GrossAmount.Amount), CurrencyCode);
    }

    private InvoiceLine GetLine(Guid lineId)
    {
        if (lineId == Guid.Empty)
            throw new DomainException(DomainErrors.LineIdInvalid);

        return _lines.FirstOrDefault(x => x.Id == lineId)
            ?? throw new DomainException(DomainErrors.LineIdNotFound);
    }

    private void EnsureUniqueLineId(Guid lineId)
    {
        if (lineId == Guid.Empty)
            throw new DomainException(DomainErrors.LineIdInvalid);

        if (_lines.Any(x => x.Id == lineId))
            throw new DomainException(DomainErrors.LineIdDuplicate);
    }

    private int GetNextPosition()
    {
        return _lines.Count + 1;
    }

    private void ReorderLines()
    {
        for (var index = 0; index < _lines.Count; index++)
        {
            _lines[index].ChangePosition(index + 1);
        }
    }

    private void EnsureCurrencyMatches(Money money)
    {
        if (money.CurrencyCode != CurrencyCode)
            throw new DomainException(DomainErrors.CurrencyMismatch);
    }

    private void EnsureDraft()
    {
        if (Status != InvoiceStatus.Draft)
            throw new DomainException(DomainErrors.InvoiceNotDraft);
    }

    private static void ValidateDates(
        DateOnly issueDate,
        DateOnly dueDate)
    {
        if (issueDate == default)
            throw new DomainException(DomainErrors.IssueDateRequired);

        if (dueDate == default)
            throw new DomainException(DomainErrors.DueDateRequired);

        if (dueDate < issueDate)
            throw new DomainException(DomainErrors.DueDateInvalid);
    }

    private static void ValidateTenantId(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new DomainException(DomainErrors.TenantIdRequired);
    }

    private static void ValidateId(Guid id)
    {
        if (id == Guid.Empty)
            throw new DomainException(DomainErrors.IdRequired);
    }

    private static void ValidateUpdatedBy(Guid updatedBy)
    {
        if (updatedBy == Guid.Empty)
            throw new DomainException(DomainErrors.UpdatedByRequired);
    }

    private static void ValidateIssuedBy(Guid issuedBy)
    {
        if (issuedBy == Guid.Empty)
            throw new DomainException(DomainErrors.IssuedByRequired);
    }

    private void ValidateUpdatedAtUtc(DateTimeOffset updatedAtUtc)
    {
        if (updatedAtUtc == default)
            throw new DomainException(DomainErrors.UpdatedAtUtcRequired);

        updatedAtUtc = updatedAtUtc.ToUniversalTime();

        if (updatedAtUtc < CreatedAtUtc)
            throw new DomainException(DomainErrors.UpdatedAtUtcInvalid);

        if (UpdatedAtUtc.HasValue && updatedAtUtc < UpdatedAtUtc.Value)
            throw new DomainException(DomainErrors.UpdatedAtUtcInvalid);
    }
}
