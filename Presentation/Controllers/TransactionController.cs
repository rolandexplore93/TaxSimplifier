using Application.Queries.Transactions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using System.Security.Claims;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TransactionController : ControllerBase
{
    private readonly IMediator _mediator;

    public TransactionController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get current user's transaction history
    /// </summary>
    /// <remarks>
    /// Returns all transactions for the authenticated user, ordered by most recent first.
    /// Includes service payments, refunds, and withdrawal disbursements.
    /// </remarks>
    [HttpGet]
    public async Task<ActionResult<BaseResponse<GetTransactionsResult>>> GetTransactions()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<GetTransactionsResult>(false, "User not authenticated. Please login.", null));
        }

        var query = new GetTransactionsQuery { UserId = Guid.Parse(userId) };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetTransactionsResult>(
            true,
            "Transaction history retrieved successfully",
            result));
    }
}
