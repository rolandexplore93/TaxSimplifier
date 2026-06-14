using Application.Commands.TaxReturns;
using Application.DTOs.TaxReturn;
using Application.Queries.TaxReturns;
using Domain.Helpers;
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
    /// Get all tax returns summary for the current user, grouped by year (current year first)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<BaseResponse<GetTaxReturnsSummaryResult>>> GetTaxReturnsSummary()
    {
        var query = new GetTaxReturnsSummaryQuery();
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxReturnsSummaryResult>(true, "Tax returns retrieved successfully", result));
    }

    /// <summary>
    /// Get tax profile details, bookkeeping records and documents for a specific tax filing case
    /// </summary>
    [HttpGet("{taxFilingCaseId}")]
    public async Task<ActionResult<BaseResponse<GetTaxReturnDetailResult>>> GetTaxReturnDetail(Guid taxFilingCaseId)
    {
        var query = new GetTaxReturnDetailQuery { TaxFilingCaseId = taxFilingCaseId };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxReturnDetailResult>(true, "Tax return details retrieved successfully", result));
    }

    /// <summary>
    /// Get FMT tax return detail for staff and practitioner roles by tax filing case ID.
    /// </summary>
    [HttpGet("fmt/{taxFilingCaseId}")]
    [Authorize(Roles = "TaxExpertLead,TaxExpert,TaxPractitioner,Admin,Support,Developer")]
    public async Task<ActionResult<BaseResponse<FMTTaxReturnDetailResponse>>> GetFMTTaxReturnDetail(Guid taxFilingCaseId)
    {
        var query = new GetFMTTaxReturnDetailQuery { TaxFilingCaseId = taxFilingCaseId };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<FMTTaxReturnDetailResponse>(true, "Tax return details retrieved successfully", result));
    }

    /// <summary>
    /// Get tax filing cases for TEL and admin users
    /// </summary>
    /// <param name="query">Pagination parameters (default: page 1, 50 items per page)</param>
    [HttpGet("tax-filing-cases")]
    [Authorize(Roles = "TaxExpertLead,Admin,Support,Developer")]
    public async Task<ActionResult<BaseResponse<GetTaxFilingCasesResponse>>> GetActiveTaxFilingCases(
        [FromQuery] GetTaxFilingCasesQuery query)
    {
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTaxFilingCasesResponse>(true, "Tax filing cases retrieved successfully", result));
    }

    /// <summary>
    /// Get assigned tax filings for the current TEL/TE/TPN user.
    /// </summary>
    [HttpGet("assigned-tax-filings")]
    [Authorize(Roles = "TaxExpertLead,TaxExpert,TaxPractitioner")]
    public async Task<ActionResult<BaseResponse<GetAssignedTaxFilingsResponse>>> GetAssignedTaxFilings([FromQuery] GetAssignedTaxFilingsQuery query)
    {
        var result = await _mediator.Send(query);
        return Ok(new BaseResponse<GetAssignedTaxFilingsResponse>(true, "Assigned tax filings retrieved successfully", result));
    }

    /// <summary>
    /// Assign or reassign a tax filing case to a TE or TEL
    /// </summary>
    /// <param name="command">Assignment details including tax filing case ID and assignee user ID</param>
    [HttpPost("tax-filing-case/assign")]
    [Authorize(Roles = "TaxExpertLead,Admin")]
    public async Task<ActionResult<BaseResponse<AssignTaxExpertResult>>> AssignTaxExpert([FromBody] AssignTaxExpertCommand command)
    {
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<AssignTaxExpertResult>(
            true,
            result.IsReassignment
                ? "Tax expert reassigned successfully"
                : "Tax expert assigned successfully",
            result));
    }

    /// <summary>
    /// Update tax filing profile data for a tax filing case.
    /// </summary>
    /// <remarks>
    /// Accepts any combination of: NIN (Individual), CACRegistrationNo (Business), TIN, and Address fields.
    /// Business rules enforce step ordering:
    /// Individual: NIN must exist before TIN.
    /// Business: CAC must exist before TIN.
    /// </remarks>
    [HttpPatch("{taxFilingCaseId}/profile-data")]
    [Authorize(Roles = DomainUtil.Set5)]
    public async Task<ActionResult<BaseResponse<object>>> UpdateTaxFilingProfileData(Guid taxFilingCaseId, [FromBody] UpdateTaxFilingProfileDataCommand command)
    {
        command.TaxFilingCaseId = taxFilingCaseId;
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(true, "Tax filing profile data updated successfully", null));
    }

    /// <summary>
    /// Update fields on a tax filing case
    /// </summary>
    [HttpPatch("{taxFilingCaseId}")]
    public async Task<ActionResult<BaseResponse<object>>> UpdateTaxFilingCase(
        Guid taxFilingCaseId,
        [FromBody] UpdateTaxFilingCaseCommand command,
        CancellationToken cancellationToken)
    {
        command.TaxFilingCaseId = taxFilingCaseId;
        await _mediator.Send(command, cancellationToken);
        return Ok(new BaseResponse<object>(true, "Tax filing case updated successfully.", null));
    }

    /// <summary>
    /// Get VAT totals for all 12 months of a tax year
    /// </summary>
    /// <remarks>
    [HttpGet("vat-summary/year")]
    [Authorize(Roles = DomainUtil.Set5)]
    public async Task<ActionResult<BaseResponse<GetVatYearSummaryResult>>> GetVatYearSummary([FromQuery] GetVatYearSummaryQuery query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(new BaseResponse<GetVatYearSummaryResult>(true, "VAT year summary retrieved successfully", result));
    }

    /// <summary>
    /// Get VAT detail and paginated transaction records for a specific month
    /// </summary>
    /// <remarks>
    [HttpGet("vat-summary/month")]
    [Authorize(Roles = DomainUtil.Set5)]
    public async Task<ActionResult<BaseResponse<GetVatMonthDetailResult>>> GetVatMonthDetail([FromQuery] GetVatMonthDetailQuery query, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(new BaseResponse<GetVatMonthDetailResult>(true, "VAT month detail retrieved successfully", result));
    }

    /// <summary>
    /// Update VAT remittance status for a specific month of a tax filing case.
    /// </summary>
    [HttpPatch("{taxFilingCaseId}/vat-remittance")]
    [Authorize(Roles = DomainUtil.Set5)]
    public async Task<ActionResult<BaseResponse<UpdateVATRemittanceStatusResult>>> UpdateVATRemittanceStatus(
        Guid taxFilingCaseId,
        [FromBody] UpdateVATRemittanceStatusCommand command,
        CancellationToken cancellationToken)
    {
        command.TaxFilingCaseId = taxFilingCaseId;
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(new BaseResponse<UpdateVATRemittanceStatusResult>(true, "VAT remittance status updated successfully", result));
    }
}
