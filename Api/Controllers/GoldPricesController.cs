using ErpMinero.Api.Contracts.Operations;
using ErpMinero.Api.Security;
using ErpMinero.Application.Pricing;
using ErpMinero.Domain.Security;
using MapsterMapper;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpMinero.Api.Controllers;

[ApiController]
[Route("api/gold-prices")]
[Authorize]
public sealed class GoldPricesController(ISender sender, IMapper mapper) : ControllerBase
{
    [HttpGet("current")]
    [RequirePermission(SystemPermissions.ClosuresRead)]
    [ProducesResponseType<GoldPriceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GoldPriceResponse>> GetCurrent(CancellationToken ct)
    {
        var result = await sender.Send(new GetCurrentGoldPriceQuery(), ct);
        return Ok(mapper.Map<GoldPriceResponse>(result));
    }

    [HttpGet]
    [RequirePermission(SystemPermissions.ClosuresRead)]
    [ProducesResponseType<IReadOnlyList<GoldPriceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GoldPriceResponse>>> GetHistory(
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new GetGoldPricesHistoryQuery(limit), ct);
        return Ok(mapper.Map<IReadOnlyList<GoldPriceResponse>>(result));
    }

    [HttpPost]
    [RequirePermission(SystemPermissions.ClosuresCreate)]
    [ProducesResponseType<GoldPriceResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GoldPriceResponse>> Register(
        [FromBody] RegisterGoldPriceRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<RegisterGoldPriceCommand>(request);
        var result = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<GoldPriceResponse>(result));
    }
}
