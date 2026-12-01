using ErpMinero.Api.Contracts.Operations;
using ErpMinero.Api.Security;
using ErpMinero.Application.Operations.Closures;
using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Security;
using MapsterMapper;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpMinero.Api.Controllers;

[ApiController]
[Route("api/purchase-closures")]
[Authorize]
public sealed class PurchaseClosuresController(ISender sender, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [RequirePermission(SystemPermissions.ClosuresRead)]
    [ProducesResponseType<IReadOnlyList<PurchaseClosureDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PurchaseClosureDetailResponse>>> GetAll(
        [FromQuery] PurchaseClosureStatus? status,
        [FromQuery] Guid? supplierId,
        [FromQuery] Guid? deliveryId,
        CancellationToken ct)
    {
        var query = new GetPurchaseClosuresQuery(status, supplierId, deliveryId);
        var result = await sender.Send(query, ct);
        return Ok(mapper.Map<IReadOnlyList<PurchaseClosureDetailResponse>>(result));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(SystemPermissions.ClosuresRead)]
    [ProducesResponseType<PurchaseClosureDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseClosureDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetPurchaseClosureByIdQuery(id), ct);
        return Ok(mapper.Map<PurchaseClosureDetailResponse>(result));
    }

    [HttpPost]
    [RequirePermission(SystemPermissions.ClosuresCreate)]
    [ProducesResponseType<PurchaseClosureDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseClosureDetailResponse>> Create(
        [FromBody] CreatePurchaseClosureRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<CreatePurchaseClosureCommand>(request);
        var result = await sender.Send(command, ct);
        var response = mapper.Map<PurchaseClosureDetailResponse>(result);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission(SystemPermissions.ClosuresApprove)]
    [ProducesResponseType<PurchaseClosureDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseClosureDetailResponse>> Approve(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new ApprovePurchaseClosureCommand(id), ct);
        return Ok(mapper.Map<PurchaseClosureDetailResponse>(result));
    }

    [HttpPost("{id:guid}/confirm-payment")]
    [RequirePermission(SystemPermissions.ClosuresConfirm)]
    [ProducesResponseType<PurchaseClosureDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseClosureDetailResponse>> ConfirmPayment(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new ConfirmPurchaseClosurePaymentCommand(id), ct);
        return Ok(mapper.Map<PurchaseClosureDetailResponse>(result));
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission(SystemPermissions.ClosuresApprove)]
    [ProducesResponseType<PurchaseClosureDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseClosureDetailResponse>> Reject(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new RejectPurchaseClosureCommand(id), ct);
        return Ok(mapper.Map<PurchaseClosureDetailResponse>(result));
    }
}
