using InvoiceFlow.BuildingBlocks.Authorization;
using InvoiceFlow.Identity.Application;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceFlow.Identity.Api.Controllers;

[ApiController]
[TenantScoped]
[Route("api/{tenantId:guid}/tenantContext")]
public class TenantContextController(IMediator mediator) : ApiController
{
    [TenantUserOrServiceClient]
    [HttpGet]
    public async Task<IActionResult> GetById([FromRoute] Guid tenantId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetTenantContextQuery(tenantId), ct);
        return result.ToActionResult();
    }
}
