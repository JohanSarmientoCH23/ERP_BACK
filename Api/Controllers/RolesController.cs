using ErpMinero.Api.Contracts.Security;
using ErpMinero.Api.Security;
using ErpMinero.Application.Security.Roles;
using ErpMinero.Domain.Security;
using MapsterMapper;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpMinero.Api.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize]
public sealed class RolesController(ISender sender, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [RequirePermission(SystemPermissions.RolesRead)]
    [ProducesResponseType<IReadOnlyList<RoleDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoleDetailResponse>>> GetAll(CancellationToken ct)
    {
        var result = await sender.Send(new GetRolesQuery(), ct);
        return Ok(mapper.Map<IReadOnlyList<RoleDetailResponse>>(result));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(SystemPermissions.RolesRead)]
    [ProducesResponseType<RoleDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetRoleByIdQuery(id), ct);
        return Ok(mapper.Map<RoleDetailResponse>(result));
    }

    [HttpPost]
    [RequirePermission(SystemPermissions.RolesManage)]
    [ProducesResponseType<RoleDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleDetailResponse>> Create(
        [FromBody] CreateRoleRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<CreateRoleCommand>(request);
        var result = await sender.Send(command, ct);
        var response = mapper.Map<RoleDetailResponse>(result);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(SystemPermissions.RolesManage)]
    [ProducesResponseType<RoleDetailResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDetailResponse>> Update(
        Guid id,
        [FromBody] UpdateRoleRequest request,
        CancellationToken ct)
    {
        var command = new UpdateRoleCommand(id, request.Name, request.Description);
        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<RoleDetailResponse>(result));
    }

    [HttpPut("{id:guid}/permissions")]
    [RequirePermission(SystemPermissions.RolesManage)]
    [ProducesResponseType<RoleDetailResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RoleDetailResponse>> AssignPermissions(
        Guid id,
        [FromBody] AssignRolePermissionsRequest request,
        CancellationToken ct)
    {
        var command = new AssignRolePermissionsCommand(id, request.PermissionIds);
        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<RoleDetailResponse>(result));
    }

    [HttpGet("permissions")]
    [RequirePermission(SystemPermissions.RolesRead)]
    [ProducesResponseType<IReadOnlyList<PermissionResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PermissionResponse>>> GetPermissions(
        [FromQuery] string? module,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetPermissionsQuery(module), ct);
        return Ok(mapper.Map<IReadOnlyList<PermissionResponse>>(result));
    }

    [HttpPost("permissions")]
    [RequirePermission(SystemPermissions.RolesManage)]
    [ProducesResponseType<PermissionResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PermissionResponse>> CreatePermission(
        [FromBody] CreatePermissionRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<CreatePermissionCommand>(request);
        var result = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<PermissionResponse>(result));
    }
}
