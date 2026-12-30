using System.ComponentModel.DataAnnotations;
using InvoiceFlow.BuildingBlocks.Authorization;
using InvoiceFlow.BuildingBlocks.Authorization.Claims;
using InvoiceFlow.BuildingBlocks.Authorization.Policies;
using InvoiceFlow.Invoices.Application;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceFlow.Invoices.Api;

[ApiController]
[TenantScoped]
[Route("api/{tenantId:guid}/invoices")]
public class InvoicesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.InvoiceRead)]
    public async Task<IActionResult> GetAll(
        [FromRoute][Required] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetInvoicesQuery(tenantId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("{invoiceId:guid}")]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.InvoiceRead)]
    public async Task<IActionResult> GetById(
        [FromRoute][Required] Guid tenantId,
        [FromRoute][Required] Guid invoiceId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetInvoiceByIdQuery(tenantId, invoiceId), cancellationToken);
        return result.ToActionResult();
    }

    [HttpGet("number/{invoiceNumber}")]
    [TenantUserOrServiceClient]
    [HasPermission(SystemPermissions.InvoiceRead)]
    public async Task<IActionResult> GetByNumber([FromRoute] Guid tenantId, [FromRoute] string invoiceNumber, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetInvoiceByNumberQuery(tenantId, invoiceNumber), cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost]
    [TenantUserLogin]
    [HasPermission(SystemPermissions.InvoiceCreate)]
    public async Task<IActionResult> Create(
        [FromRoute][Required] Guid tenantId,
        [FromBody][Required] CreateInvoiceRequest request,
        [FromHeader(Name = "Idempotency-Key")][Required] string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(InvoiceFlowClaimTypes.UserId)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var result = await mediator.Send(request.ToCommand(idempotencyKey, tenantId, userId), cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { tenantId, invoiceId = result.Value!.Id }, result.Value)
            : result.ToActionResult();
    }

    [HttpPost("{invoiceId:guid}/line")]
    [TenantUserLogin]
    [HasPermission(SystemPermissions.InvoiceCreate)]
    public async Task<IActionResult> AddLine(
        [FromRoute][Required] Guid tenantId,
        [FromRoute][Required] Guid invoiceId,
        [FromBody][Required] AddInvoiceLineRequest request,
        [FromHeader(Name = "Idempotency-Key")][Required] string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(InvoiceFlowClaimTypes.UserId)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var result = await mediator.Send(request.ToCommand(idempotencyKey, tenantId, invoiceId, userId), cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { tenantId, invoiceId = result.Value!.Id }, result.Value)
            : result.ToActionResult();
    }

    [HttpPost("{invoiceId:guid}/Issue")]
    [TenantUserLogin]
    [HasPermission(SystemPermissions.InvoiceIssue)]
    public async Task<IActionResult> Issue(
        [FromRoute][Required] Guid tenantId,
        [FromRoute][Required] Guid invoiceId,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(InvoiceFlowClaimTypes.UserId)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var result = await mediator.Send(new IssueInvoiceCommand(tenantId, userId, invoiceId), cancellationToken);
        return result.ToActionResult();
    }
}
