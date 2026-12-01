using ErpMinero.Api.Contracts.Operations;
using ErpMinero.Api.Security;
using ErpMinero.Application.Operations.Deliveries;
using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Security;
using MapsterMapper;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpMinero.Api.Controllers;

[ApiController]
[Route("api/deliveries")]
[Authorize]
public sealed class DeliveriesController(ISender sender, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [RequirePermission(SystemPermissions.DeliveriesRead)]
    [ProducesResponseType<IReadOnlyList<DeliveryDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DeliveryDetailResponse>>> GetAll(
        [FromQuery] Guid? supplierId,
        [FromQuery] DeliveryStatus? status,
        [FromQuery] DeliveryMethod? method,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        CancellationToken ct)
    {
        var query = new GetDeliveriesQuery(supplierId, status, method, fromDate, toDate);
        var result = await sender.Send(query, ct);
        return Ok(mapper.Map<IReadOnlyList<DeliveryDetailResponse>>(result));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(SystemPermissions.DeliveriesRead)]
    [ProducesResponseType<DeliveryDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeliveryDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetDeliveryByIdQuery(id), ct);
        return Ok(mapper.Map<DeliveryDetailResponse>(result));
    }

    [HttpPost]
    [RequirePermission(SystemPermissions.DeliveriesCreate)]
    [ProducesResponseType<DeliveryDetailResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DeliveryDetailResponse>> Create(
        [FromBody] CreateDeliveryRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<CreateDeliveryCommand>(request);
        var result = await sender.Send(command, ct);
        var response = mapper.Map<DeliveryDetailResponse>(result);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPost("{id:guid}/xrf-readings")]
    [RequirePermission(SystemPermissions.DeliveriesCreate)]
    [ProducesResponseType<DeliveryDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeliveryDetailResponse>> RecordXrfReading(
        Guid id,
        [FromBody] RecordXrfReadingRequest request,
        CancellationToken ct)
    {
        var command = new RecordXrfReadingCommand(
            id,
            request.AuPct,
            request.AgPct,
            request.CuPct,
            request.AnomalyTolerancePct);

        var result = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<DeliveryDetailResponse>(result));
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission(SystemPermissions.DeliveriesApprove)]
    [ProducesResponseType<DeliveryDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeliveryDetailResponse>> Approve(
        Guid id,
        [FromBody] ApproveDeliveryRequest? request,
        CancellationToken ct)
    {
        var command = new ApproveDeliveryCommand(id, request?.FinalPurity);
        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<DeliveryDetailResponse>(result));
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission(SystemPermissions.DeliveriesApprove)]
    [ProducesResponseType<DeliveryDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeliveryDetailResponse>> Reject(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new RejectDeliveryCommand(id), ct);
        return Ok(mapper.Map<DeliveryDetailResponse>(result));
    }
}
