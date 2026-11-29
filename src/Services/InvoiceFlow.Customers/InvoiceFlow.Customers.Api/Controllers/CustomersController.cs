using InvoiceFlow.BuildingBlocks.Authorization.Policies;
using InvoiceFlow.Customers.Application;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using InvoiceFlow.BuildingBlocks.Authorization;

namespace InvoiceFlow.Customers.Api;

[ApiController]
[TenantScoped]
[Route("api/{tenantId:guid}/customers")]
public class CustomersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.CustomerRead)]
    public async Task<IActionResult> GetAll([FromRoute] Guid tenantId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCustomersQuery(tenantId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{customerId:guid}")]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.CustomerRead)]
    public async Task<IActionResult> GetById([FromRoute] Guid tenantId, [FromRoute] Guid customerId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCustomerByIdQuery(tenantId, customerId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("code/{customerCode}")]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.CustomerRead)]
    public async Task<IActionResult> GetByCode([FromRoute] Guid tenantId, [FromRoute] string customerCode, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCustomerByCodeQuery(tenantId, customerCode), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost]
    [TenantUserLogin]
    [HasPermission(SystemPermissions.CustomerCreate)]
    public async Task<IActionResult> Create([FromRoute] Guid tenantId, [FromBody] CreateCustomerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(request.ToCommand(tenantId), ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { tenantId, customerId = result.Value!.Id }, result.Value)
            : result.ToActionResult();
    }

    [HttpPatch("{customerId:guid}")]
    [TenantUserLogin]
    [HasPermission(SystemPermissions.CustomerUpdate)]
    public async Task<IActionResult> Update([FromRoute] Guid tenantId, [FromRoute] Guid customerId, [FromBody] UpdateCustomerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(request.ToCommand(tenantId, customerId), ct);
        return result.ToActionResult();
    }

    [HttpPost("activate/{customerId:guid}")]
    [TenantUserLogin]
    [HasPermission(SystemPermissions.CustomerStatusManage)]
    public async Task<IActionResult> Activate([FromRoute] Guid tenantId, [FromRoute] Guid customerId, CancellationToken ct)
    {
        var result = await mediator.Send(new ActivateCustomerCommand(tenantId, customerId), ct);
        return result.ToActionResult();
    }

    [HttpDelete("deactivate/{customerId:guid}")]
    [TenantUserLogin]
    [HasPermission(SystemPermissions.CustomerStatusManage)]
    public async Task<IActionResult> Deactivate([FromRoute] Guid tenantId, [FromRoute] Guid customerId, CancellationToken ct)
    {
        var result = await mediator.Send(new DeactivateCustomerCommand(tenantId, customerId), ct);
        return result.ToActionResult();
    }
}
