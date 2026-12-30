using InvoiceFlow.Invoices.Application;

namespace InvoiceFlow.Invoices.Api;

public static class Mapper
{
    public static CreateInvoiceCommand ToCommand(this CreateInvoiceRequest request, string IdempotencyKey, Guid tenantId, Guid createdBy)
    {
        return new CreateInvoiceCommand(
            IdempotencyKey,
            tenantId,
            createdBy,
            request.CustomerCode,
            request.InvoiceNotes);
    }

    public static AddInvoiceLineCommand ToCommand(this AddInvoiceLineRequest request, string IdempotencyKey, Guid tenantId, Guid invoiceId, Guid updatedBy)
    {
        return new AddInvoiceLineCommand(
            IdempotencyKey,
            tenantId,
            invoiceId,
            updatedBy,
            request.ProductCode,
            request.Quantity,
            request.DiscountRate);
    }
}
