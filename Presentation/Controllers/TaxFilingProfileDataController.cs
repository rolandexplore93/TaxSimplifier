using Application.Commands.TaxFilingProfile;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/tax-returns/{taxFilingCaseId}/profile-data")]
public class TaxFilingProfileDataController : ControllerBase
{
    private readonly IMediator _mediator;

    public TaxFilingProfileDataController(IMediator mediator)
    {
        _mediator = mediator;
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
    [HttpPatch]
    public async Task<ActionResult<BaseResponse<object>>> UpdateTaxFilingProfileData(Guid taxFilingCaseId, [FromBody] UpdateTaxFilingProfileDataCommand command)
    {
        command.TaxFilingCaseId = taxFilingCaseId;
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(true, "Tax filing profile data updated successfully", null));
    }
}
