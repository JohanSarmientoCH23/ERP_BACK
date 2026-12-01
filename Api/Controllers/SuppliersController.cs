using ErpMinero.Api.Contracts.Operations;
using ErpMinero.Api.Security;
using ErpMinero.Application.Suppliers;
using ErpMinero.Domain.Security;
using ErpMinero.Domain.Suppliers;
using MapsterMapper;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpMinero.Api.Controllers;

[ApiController]
[Route("api/suppliers")]
[Authorize]
public sealed class SuppliersController(ISender sender, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [RequirePermission(SystemPermissions.SuppliersRead)]
    [ProducesResponseType<IReadOnlyList<SupplierDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SupplierDetailResponse>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] RiskLevel? riskLevel,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetSuppliersQuery(search, isActive, riskLevel), ct);
        return Ok(mapper.Map<IReadOnlyList<SupplierDetailResponse>>(result));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(SystemPermissions.SuppliersRead)]
    [ProducesResponseType<SupplierDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupplierDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetSupplierByIdQuery(id), ct);
        return Ok(mapper.Map<SupplierDetailResponse>(result));
    }

    [HttpPost]
    [RequirePermission(SystemPermissions.SuppliersManage)]
    [ProducesResponseType<SupplierDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SupplierDetailResponse>> Create(
        [FromBody] CreateSupplierRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<CreateSupplierCommand>(request);
        var result = await sender.Send(command, ct);
        var response = mapper.Map<SupplierDetailResponse>(result);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(SystemPermissions.SuppliersManage)]
    [ProducesResponseType<SupplierDetailResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SupplierDetailResponse>> Update(
        Guid id,
        [FromBody] UpdateSupplierRequest request,
        CancellationToken ct)
    {
        var phones = request.Phones is null
            ? null
            : mapper.Map<IReadOnlyList<SupplierPhoneInput>>(request.Phones);

        var command = new UpdateSupplierCommand(
            id,
            request.PartyType,
            request.DocumentTypeCode,
            request.DocumentNumber,
            request.LegalName,
            request.TradeName,
            request.Email,
            request.RiskLevel,
            request.IsActive,
            phones);

        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<SupplierDetailResponse>(result));
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(SystemPermissions.SuppliersManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteSupplierCommand(id), ct);
        return NoContent();
    }
}
