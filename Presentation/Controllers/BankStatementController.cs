using Application.Commands.BankStatements;
using Application.Services.Identity;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BankStatementController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserIpAccessor _userIpAccessor;

    public BankStatementController(IMediator mediator, IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _userIpAccessor = userIpAccessor;
    }

    /// <summary>
    /// Upload a bank statement for a tax filing case
    /// </summary>
    /// <param name="request">Bank statement upload details</param>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] UploadBankStatementRequest request)
    {
        var command = new UploadBankStatementCommand
        {
            TaxFilingCaseId = request.TaxFilingCaseId,
            Month = request.Month,
            Year = request.Year,
            BankName = request.BankName,
            AccountNumber = request.AccountNumber,
            FileStream = request.File?.OpenReadStream(),
            FileName = request.File?.FileName,
            FileSizeInBytes = request.File?.Length,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        await _mediator.Send(command);
        return NoContent();
    }

    /// <summary>
    /// Delete a bank statement (hard delete)
    /// </summary>
    /// <remarks>
    /// <param name="bankStatementId">The ID of the bank statement to delete</param>
    [HttpDelete("{bankStatementId}")]
    public async Task<IActionResult> Delete(Guid bankStatementId)
    {
        var command = new DeleteBankStatementCommand
        {
            BankStatementId = bankStatementId,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        await _mediator.Send(command);
        return NoContent();
    }
}

/// <summary>
/// Request model for uploading a bank statement
/// </summary>
public class UploadBankStatementRequest
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }
    [Required]
    public Month Month { get; set; }
    [Required]
    [Range(2020, 2100)]
    public int Year { get; set; }
    [Required]
    [MaxLength(100)]
    public string BankName { get; set; } = string.Empty;
    [Required]
    [MaxLength(20)]
    public string AccountNumber { get; set; } = string.Empty;
    [Required]
    public IFormFile File { get; set; } = null!;
}
