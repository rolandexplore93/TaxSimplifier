using Application.DTOs.TaxReturn;
using Application.Queries.TaxReturns;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TaxReturnsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TaxReturnsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get all tax returns for the current user, grouped by year (current year first)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<BaseResponse<GetTaxReturnsResult>>> GetTaxReturns()
    {
        var query = new GetTaxReturnsQuery();
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxReturnsResult>(
            true,
            "Tax returns retrieved successfully",
            result));
    }

    /// <summary>
    /// Get detailed information for a specific tax filing case
    /// </summary>
    [HttpGet("{taxFilingCaseId}")]
    public async Task<ActionResult<BaseResponse<GetTaxReturnDetailResult>>> GetTaxReturnDetail(Guid taxFilingCaseId)
    {
        var query = new GetTaxReturnDetailQuery { TaxFilingCaseId = taxFilingCaseId };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxReturnDetailResult>(
            true,
            "Tax return details retrieved successfully",
            result));
    }
}
