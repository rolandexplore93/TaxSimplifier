using Application.Commands.FMTClasses;
using Application.Queries.FMTClasses;
using Application.Services.Identity;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class FMTClassesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserIpAccessor _userIpAccessor;

    public FMTClassesController(IMediator mediator, IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _userIpAccessor = userIpAccessor;
    }

    /// <summary>
    /// Get all FMT pricing classes with pagination and filtering
    /// </summary>
    /// <param name="pageNumber">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 50, max: 100)</param>
    /// <param name="taxCategoryId">Filter by tax category ID</param>
    /// <param name="searchTerm">Search term for filtering classes</param>
    [HttpGet]
    public async Task<ActionResult<BaseResponse<GetAllFMTClassesResult>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] Guid? taxCategoryId = null,
        [FromQuery] string? searchTerm = null)
    {
        if (pageSize > 100) pageSize = 100;

        var query = new GetAllFMTClassesQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TaxCategoryId = taxCategoryId,
            SearchTerm = searchTerm
        };

        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetAllFMTClassesResult>(
            true,
            "FMT Classes retrieved successfully",
            result));
    }

    /// <summary>
    /// Get FMT pricing class by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<BaseResponse<GetFMTClassByIdResult>>> GetById(Guid id)
    {
        var query = new GetFMTClassByIdQuery { Id = id };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetFMTClassByIdResult>(
            true,
            "FMT Class retrieved successfully",
            result));
    }

    /// <summary>
    /// Get FMT pricing class by package key enum
    /// </summary>
    [HttpGet("packagekey/{packageKey}")]
    public async Task<ActionResult<BaseResponse<GetFMTClassByPackageKeyResult>>> GetByPackageKey(
        TaxReturnsPackageKey packageKey)
    {
        var query = new GetFMTClassByPackageKeyQuery { PackageKey = packageKey };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetFMTClassByPackageKeyResult>(
            true,
            "FMT Class retrieved successfully",
            result));
    }

    /// <summary>
    /// Get all FMT pricing classes for a specific tax category
    /// </summary>
    [HttpGet("category/{categoryId}")]
    public async Task<ActionResult<BaseResponse<GetFMTClassesByTaxCategoryResult>>> GetByCategory(
      Guid categoryId)
    {
        var query = new GetFMTClassesByTaxCategoryQuery { TaxCategoryId = categoryId };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetFMTClassesByTaxCategoryResult>(
            true,
            "FMT Classes retrieved successfully",
            result));
    }

    /// <summary>
    /// Create a new FMT pricing class
    /// </summary>
    /// <remarks>
    /// Requires Admin or FMTClass write permission.
    /// Auto-populates denormalized tax category fields.
    /// Validates income range overlaps and package key uniqueness.
    /// </remarks>
    [HttpPost]
    public async Task<ActionResult<BaseResponse<CreateFMTClassResult>>> Create(
        [FromBody] CreateFMTClassCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            new BaseResponse<CreateFMTClassResult>(
                true,
                "FMT Class created successfully",
                result));
    }

    /// <summary>
    /// Update an existing FMT pricing class
    /// </summary>
    /// <remarks>
    /// Requires Admin or FMTClass update permission.
    /// Tax category cannot be changed.
    /// Validates income range overlaps and package key uniqueness.
    /// </remarks>
    [HttpPut("{id}")]
    public async Task<ActionResult<BaseResponse<object>>> Update(
        Guid id,
        [FromBody] UpdateFMTClassCommand command)
    {
        command.Id = id;
        command.IpAddress = _userIpAccessor.GetUserIp();
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            "FMT Class updated successfully",
            null));
    }

    /// <summary>
    /// Delete an FMT pricing class
    /// </summary>
    /// <remarks>
    /// Requires Admin or FMTClass delete permission.
    /// </remarks>
    [HttpDelete("{id}")]
    public async Task<ActionResult<BaseResponse<object>>> Delete(Guid id)
    {
        var command = new DeleteFMTClassCommand
        {
            Id = id,
            IpAddress = _userIpAccessor.GetUserIp()
        };
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            "FMT Class deleted successfully",
            null));
    }
}
