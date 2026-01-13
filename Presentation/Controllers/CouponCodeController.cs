using Application.Commands.CouponCodes;
using Application.Services.Identity;
using Authorization.Behaviors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/coupon-codes")]
[Authorize(Roles = "Admin")]
public class CouponCodeController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserIpAccessor _userIpAccessor;

    public CouponCodeController(
        IMediator mediator,
        ICurrentUserService currentUserService,
        IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _currentUserService = currentUserService;
        _userIpAccessor = userIpAccessor;
    }

    /// <summary>
    /// Create a new coupon code
    /// </summary>
    /// <remarks>
    /// Code must be 8-20 alphanumeric characters.
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<CouponCodeResult>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> CreateCouponCode(
        [FromBody] CreateCouponCodeCommand command)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        command.UserId = userContext?.UserId;
        command.UserEmail = userContext?.Email;
        command.Roles = userContext?.Roles;
        command.IpAddress = _userIpAccessor.GetUserIp();

        var result = await _mediator.Send(command);

        return StatusCode(StatusCodes.Status201Created,
            new BaseResponse<CouponCodeResult>(true, "Coupon code created successfully", result));
    }

    /// <summary>
    /// Update an existing coupon code
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(BaseResponse<CouponCodeResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> UpdateCouponCode(
        Guid id,
        [FromBody] UpdateCouponCodeCommand command)
    {
        command.Id = id;

        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        command.UserId = userContext?.UserId;
        command.UserEmail = userContext?.Email;
        command.Roles = userContext?.Roles;
        command.IpAddress = _userIpAccessor.GetUserIp();

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CouponCodeResult>(true, "Coupon code updated successfully", result));
    }

    /// <summary>
    /// Deactivate a coupon code by id
    /// </summary>
    [HttpPatch("{id:guid}/deactivate")]
    [ProducesResponseType(typeof(BaseResponse<CouponCodeResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> DeactivateCouponCodeById(Guid id)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        var command = new DeactivateCouponCodeCommand
        {
            Id = id,
            UserId = userContext?.UserId,
            UserEmail = userContext?.Email,
            Roles = userContext?.Roles,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CouponCodeResult>(true, "Coupon code deactivated successfully", result));
    }

    /// <summary>
    /// Deactivate a coupon code by code name
    /// </summary>
    [HttpPatch("code/{code}/deactivate")]
    [ProducesResponseType(typeof(BaseResponse<CouponCodeResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> DeactivateCouponCodeByCode(string code)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        var command = new DeactivateCouponCodeCommand
        {
            Code = code,
            UserId = userContext?.UserId,
            UserEmail = userContext?.Email,
            Roles = userContext?.Roles,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CouponCodeResult>(true, "Coupon code deactivated successfully", result));
    }
}
