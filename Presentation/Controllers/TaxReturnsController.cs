using Application.Commands.TaxFilingCases;
using Application.DTOs.TaxReturn;
using Application.Queries.TaxFilingCases;
using Application.Queries.TaxReturns;
using Application.Services.Identity;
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
    private readonly IUserIpAccessor _userIpAccessor;

    public TaxReturnsController(IMediator mediator, IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _userIpAccessor = userIpAccessor;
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

    /// <summary>
    /// Get tax filing cases for TEL and admin users
    /// </summary>
    /// <param name="query">Pagination parameters (default: page 1, 50 items per page)</param>
    [HttpGet("tax-filing-cases")]
    [Authorize(Roles = "TaxExpertLead,Admin")]
    public async Task<ActionResult<BaseResponse<GetTaxFilingCasesResult>>> GetActiveTaxFilingCases(
        [FromQuery] GetTaxFilingCasesQuery query)
    {
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxFilingCasesResult>(
            true,
            "Tax filing cases retrieved successfully",
            result));
    }

    /// <summary>
    /// Assign or reassign a tax filing case to a TE or TEL
    /// </summary>
    /// <param name="command">Assignment details including tax filing case ID and assignee user ID</param>
    [HttpPost("tax-filing-case/assign")]
    [Authorize(Roles = "TaxExpertLead,Admin")]
    public async Task<ActionResult<BaseResponse<AssignTaxExpertResult>>> AssignTaxExpert(
        [FromBody] AssignTaxExpertCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<AssignTaxExpertResult>(
            true,
            result.IsReassignment
                ? "Tax expert reassigned successfully"
                : "Tax expert assigned successfully",
            result));
    }
}
