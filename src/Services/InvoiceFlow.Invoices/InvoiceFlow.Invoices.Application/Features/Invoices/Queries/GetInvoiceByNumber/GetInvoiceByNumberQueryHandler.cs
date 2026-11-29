using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Invoices.Domain;
using MediatR;

namespace InvoiceFlow.Invoices.Application;

internal sealed class GetInvoiceByNumberQueryHandler(IInvoicesRepository invoicesRepository)
    : IRequestHandler<GetInvoiceByNumberQuery, Result<InvoiceDto>>
{
    public async Task<Result<InvoiceDto>> Handle(GetInvoiceByNumberQuery qry, CancellationToken cancellationToken)
    {
        var invoiceNumber = InvoiceNumber.Create(qry.InvoiceNumber);
        var invoice = await invoicesRepository.GetIssuedInvoiceByNumberAsync(qry.TenantId, invoiceNumber, cancellationToken);

        if (invoice == null)
            return Result<InvoiceDto>.Failure(ApplicationErrors.InvoiceNotFound);

        return Result<InvoiceDto>.Success(invoice.ToDto());
    }
}
