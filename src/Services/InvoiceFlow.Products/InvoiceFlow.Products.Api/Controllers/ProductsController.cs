using InvoiceFlow.BuildingBlocks.Authorization;
using InvoiceFlow.BuildingBlocks.Authorization.Policies;
using InvoiceFlow.Products.Application;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceFlow.Products.Api.Controllers;

[ApiController]
[TenantScoped]
[Route("api/{tenantId:guid}/products")]
public class ProductsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.ProductRead)]
    public async Task<IActionResult> GetAll([FromRoute] Guid tenantId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetProductsQuery(tenantId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{productId:guid}")]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.ProductRead)]
    public async Task<IActionResult> GetById([FromRoute] Guid tenantId, [FromRoute] Guid productId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetProductByIdQuery(tenantId, productId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("code/{productCode}")]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.ProductRead)]
    public async Task<IActionResult> GetByCode([FromRoute] Guid tenantId, [FromRoute] string productCode, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetProductByCodeQuery(tenantId, productCode), cancellationToken);
        return result.ToActionResult();
    }
}
