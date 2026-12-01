using ErpMinero.Api.Contracts.Security;
using ErpMinero.Api.Security;
using ErpMinero.Application.Security.Users;
using ErpMinero.Domain.Security;
using MapsterMapper;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpMinero.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(ISender sender, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [RequirePermission(SystemPermissions.UsersRead)]
    [ProducesResponseType<IReadOnlyList<UserDetailResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserDetailResponse>>> GetAll(
        [FromQuery] Guid? companyId,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetUsersQuery(companyId, search), ct);
        return Ok(mapper.Map<IReadOnlyList<UserDetailResponse>>(result));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(SystemPermissions.UsersRead)]
    [ProducesResponseType<UserDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetUserByIdQuery(id), ct);
        return Ok(mapper.Map<UserDetailResponse>(result));
    }

    [HttpPost]
    [RequirePermission(SystemPermissions.UsersManage)]
    [ProducesResponseType<UserDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDetailResponse>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<CreateUserCommand>(request);
        var result = await sender.Send(command, ct);
        var response = mapper.Map<UserDetailResponse>(result);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(SystemPermissions.UsersManage)]
    [ProducesResponseType<UserDetailResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailResponse>> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken ct)
    {
        var command = new UpdateUserCommand(id, request.FullName, request.Email, request.IsActive);
        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<UserDetailResponse>(result));
    }

    [HttpPut("{id:guid}/roles")]
    [RequirePermission(SystemPermissions.UsersManage)]
    [ProducesResponseType<UserDetailResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailResponse>> AssignRoles(
        Guid id,
        [FromBody] AssignUserRolesRequest request,
        CancellationToken ct)
    {
        var command = new AssignUserRolesCommand(id, request.RoleIds);
        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<UserDetailResponse>(result));
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(SystemPermissions.UsersManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteUserCommand(id), ct);
        return NoContent();
    }
}
