using InvoiceFlow.BuildingBlocks.Application;
using InvoiceFlow.Customers.Domain;
using MediatR;

namespace InvoiceFlow.Customers.Application;

internal sealed class GetCustomerByCodeQueryHandler(ICustomersRepository customersRepository)
    : IRequestHandler<GetCustomerByCodeQuery, Result<CustomerDto>>
{
    public async Task<Result<CustomerDto>> Handle(GetCustomerByCodeQuery qry, CancellationToken cancellationToken)
    {
        var customerCode = CustomerCode.Create(qry.CustomerCode);
        var customer = await customersRepository.GetActiveCustomerByCodeAsync(qry.TenantId, customerCode, cancellationToken);

        if (customer is null)
            return Result<CustomerDto>.Failure(ApplicationErrors.CustomerNotFound);

        return Result<CustomerDto>.Success(customer.ToDto());
    }
}
