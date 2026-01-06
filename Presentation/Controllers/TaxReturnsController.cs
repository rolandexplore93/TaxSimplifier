using Application.Common.Models;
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

    [HttpGet]
    [ResponseCache(Duration = 600)]
    public async Task<ActionResult<BaseResponse<GetTaxReturnsByYearResult>>> GetTaxReturns(
      [FromQuery] int? year = null)
    {
        var query = new GetTaxReturnsByYearQuery { Year = year };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxReturnsByYearResult>(
            true,
            "Tax returns retrieved successfully",
            result));
    }

    [HttpGet("{taxFilingCaseId}")]
    [ResponseCache(Duration = 300)]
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
