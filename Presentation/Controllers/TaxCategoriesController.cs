using Application.Commands.TaxCategories;
using Application.Queries.TaxCategories;
using Application.Services.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TaxCategoriesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserIpAccessor _userIpAccessor;

    public TaxCategoriesController(IMediator mediator, IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _userIpAccessor = userIpAccessor;
    }

    /// <summary>
    /// Get all tax categories with pagination and search
    /// </summary>
    /// <param name="pageNumber">Page number (default: 1)</param>
    /// <param name="pageSize">Page size (default: 50, max: 100)</param>
    /// <param name="searchTerm">Search term for filtering categories</param>
    [HttpGet]
    public async Task<ActionResult<BaseResponse<GetAllTaxCategoriesResult>>> GetAll(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? searchTerm = null)
    {
        if (pageSize > 100) pageSize = 100;

        var query = new GetAllTaxCategoriesQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SearchTerm = searchTerm
        };

        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetAllTaxCategoriesResult>(
            true,
            "Tax categories retrieved successfully",
            result));
    }

    /// <summary>
    /// Get tax category by ID with associated FMT classes
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<BaseResponse<GetTaxCategoryByIdResult>>> GetById(Guid id)
    {
        var query = new GetTaxCategoryByIdQuery { Id = id };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxCategoryByIdResult>(
            true,
            "Tax category retrieved successfully",
            result));
    }

    /// <summary>
    /// Create a new tax category
    /// </summary>
    /// <remarks>
    /// Requires Admin or TaxCategory write permission
    /// </remarks>
    [HttpPost]
    public async Task<ActionResult<BaseResponse<CreateTaxCategoryResult>>> Create(
        [FromBody] CreateTaxCategoryCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            new BaseResponse<CreateTaxCategoryResult>(
                true,
                "Tax category created successfully",
                result));
    }

    /// <summary>
    /// Update an existing tax category
    /// </summary>
    /// <remarks>
    /// Requires Admin or TaxCategory write permission.
    /// Updates denormalized fields in associated FMT classes automatically.
    /// </remarks>
    [HttpPut("{id}")]
    public async Task<ActionResult<BaseResponse<UpdateTaxCategoryResult>>> Update(
        Guid id,
        [FromBody] UpdateTaxCategoryCommand command)
    {
        command.Id = id;
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<UpdateTaxCategoryResult>(
            true,
            "Tax category updated successfully",
            result));
    }

    /// <summary>
    /// Delete a tax category
    /// </summary>
    /// <remarks>
    /// Requires Admin or TaxCategory delete permission.
    /// Cannot delete if there are associated FMT classes.
    /// </remarks>
    [HttpDelete("{id}")]
    public async Task<ActionResult<BaseResponse<object>>> Delete(Guid id)
    {
        var command = new DeleteTaxCategoryCommand
        {
            Id = id,
            IpAddress = _userIpAccessor.GetUserIp()
        };
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            "Tax category deleted successfully.",
            null));
    }
}
