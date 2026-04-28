using Application.Commands.CouponCodes;
using Application.Queries.CouponCodes;
using Authorization.Behaviors;
using Domain.Enums;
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

    public CouponCodeController(
        IMediator mediator,
        ICurrentUserService currentUserService)
    {
        _mediator = mediator;
        _currentUserService = currentUserService;
    }

    /// <summary>
    /// Validate a coupon code.
    /// Returns coupon details (discount type and value) so the frontend can calculate the discounted price.
    /// </summary>
    [AllowAnonymous]
    [Authorize]
    [HttpGet("validate")]
    public async Task<ActionResult<BaseResponse<CouponValidationQueryResult>>> ValidateCouponCode(
        [FromQuery] string code,
        [FromQuery] ServiceType? applicableService)
    {
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(new BaseResponse<CouponValidationQueryResult>(false, "Coupon code is required", null));

        var query = new ValidateCouponCodeQuery
        {
            Code = code.Trim().ToUpperInvariant(),
            ApplicableService = applicableService
        };

        var result = await _mediator.Send(query);
        return Ok(new BaseResponse<CouponValidationQueryResult>(result.IsValid, result.Message, result));
    }

    /// <summary>
    /// Get coupon codes with optional filters
    /// </summary>
    [HttpPost("search")]
    public async Task<ActionResult<BaseResponse<GetCouponCodesResult>>> GetCouponCodes(
        [FromBody] GetCouponCodesQuery query,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        query.PageNumber = pageNumber;
        query.PageSize = pageSize;

        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetCouponCodesResult>(true, "Coupon codes retrieved successfully", result));
    }

    /// <summary>
    /// Create a new coupon code
    /// </summary>
    /// <remarks>
    /// Code must be 8-20 alphanumeric characters.
    /// </remarks>
    [HttpPost]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> CreateCouponCode(
        [FromBody] CreateCouponCodeCommand command)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        command.UserId = userContext?.UserId;
        command.UserEmail = userContext?.Email;
        command.Roles = userContext?.Roles;

        var result = await _mediator.Send(command);

        return StatusCode(StatusCodes.Status201Created,
            new BaseResponse<CouponCodeResult>(true, "Coupon code created successfully", result));
    }

    /// <summary>
    /// Update an existing coupon code
    /// </summary>
    [HttpPatch("{id}")]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> UpdateCouponCode(
        Guid id,
        [FromBody] UpdateCouponCodeCommand command)
    {
        command.Id = id;

        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        command.UserId = userContext?.UserId;
        command.UserEmail = userContext?.Email;
        command.Roles = userContext?.Roles;

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CouponCodeResult>(true, "Coupon code updated successfully", result));
    }

    /// <summary>
    /// Deactivate a coupon code by ID
    /// </summary>
    [HttpPatch("{id:guid}/deactivate")]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> DeactivateCouponCodeById(Guid id)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        var command = new DeactivateCouponCodeCommand
        {
            Id = id,
            UserId = userContext?.UserId,
            UserEmail = userContext?.Email,
            Roles = userContext?.Roles
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CouponCodeResult>(true, "Coupon code deactivated successfully", result));
    }

    /// <summary>
    /// Deactivate a coupon code by code name
    /// </summary>
    [HttpPatch("code/{code}/deactivate")]
    public async Task<ActionResult<BaseResponse<CouponCodeResult>>> DeactivateCouponCodeByCode(string code)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        var command = new DeactivateCouponCodeCommand
        {
            Code = code,
            UserId = userContext?.UserId,
            UserEmail = userContext?.Email,
            Roles = userContext?.Roles
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CouponCodeResult>(true, "Coupon code deactivated successfully", result));
    }
}
