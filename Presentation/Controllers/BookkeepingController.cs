using Application.Commands.Bookkeeping;
using Application.Commands.Media;
using Application.Queries.Bookkeeping;
using Application.Queries.Media;
using Application.Services.Identity;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using System.ComponentModel.DataAnnotations;

namespace Presentation.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BookkeepingController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserIpAccessor _userIpAccessor;

    public BookkeepingController(IMediator mediator, IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _userIpAccessor = userIpAccessor;
    }

    /// <summary>
    /// Get all bookkeeping records for a tax filing case
    /// </summary>
    [HttpGet("tax-filing-case/{taxFilingCaseId}")]
    public async Task<ActionResult<BaseResponse<GetBookkeepingByTaxFilingCaseResult>>> GetByTaxFilingCase(
        Guid taxFilingCaseId,
        [FromQuery] Domain.Enums.BookkeepingType? filterByType = null)
    {
        var query = new GetBookkeepingByTaxFilingCaseQuery
        {
            TaxFilingCaseId = taxFilingCaseId,
            FilterByType = filterByType
        };

        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetBookkeepingByTaxFilingCaseResult>(
            true,
            "Bookkeeping records retrieved successfully",
            result));
    }

    /// <summary>
    /// Create a new bookkeeping record (income or expense) with optional file upload
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BaseResponse<CreateBookkeepingResult>>> Create(
        [FromForm] CreateBookkeepingRequest request)
    {
        var command = new CreateBookkeepingCommand
        {
            TaxFilingCaseId = request.TaxFilingCaseId,
            BookkeepingType = request.BookkeepingType,
            Category = request.Category,
            Description = request.Description,
            SubtotalAmount = request.SubtotalAmount,
            VATAmount = request.VATAmount,
            Currency = request.Currency,
            TransactionDate = request.TransactionDate,
            SourceOfIncome = request.SourceOfIncome,
            CountryOfIncomeSource = request.CountryOfIncomeSource,
            FileStream = request.File?.OpenReadStream(),
            FileName = request.File?.FileName,
            FileSizeInBytes = request.File?.Length,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CreateBookkeepingResult>(
            true,
            result.IsFileUploaded
                ? "Bookkeeping record created"
                : "Bookkeeping record created without receipt)",
            result));
    }

    /// <summary>
    /// Update an existing bookkeeping record
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<BaseResponse<UpdateBookkeepingResult>>> Update(
        Guid id,
        [FromBody] UpdateBookkeepingCommand command)
    {
        command.Id = id;
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<UpdateBookkeepingResult>(
            true,
            "Bookkeeping record updated successfully",
            result));
    }

    /// <summary>
    /// Delete a bookkeeping record
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult<BaseResponse<object>>> Delete(Guid id)
    {
        var command = new DeleteBookkeepingCommand
        {
            Id = id,
            IpAddress = _userIpAccessor.GetUserIp()
        };
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
         true,
        "Bookkeeping record deleted successfully",
        null));
    }

    /// <summary>
    /// Upload a file/receipt for a bookkeeping record
    /// </summary>
    [HttpPost("{bookkeepingId}/upload")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BaseResponse<UploadMediaResult>>> UploadFile(Guid bookkeepingId, [FromForm] UploadMediaCommandDto cmd)
    {
        var command = new UploadMediaCommand
        {
            BookkeepingId = bookkeepingId,
            FileStream = cmd.File.OpenReadStream(),
            FileName = cmd.File.FileName,
            FileSizeInBytes = cmd.File.Length,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<UploadMediaResult>(
            true,
            "File uploaded successfully",
            result));
    }

    public class UploadMediaCommandDto
    {
        [Required]
        public IFormFile File { get; set; }
    }

    /// <summary>
    /// Get all files for a bookkeeping record
    /// </summary>
    [HttpGet("{bookkeepingId}/files")]
    public async Task<ActionResult<BaseResponse<GetMediaByBookkeepingIdResult>>> GetFiles(Guid bookkeepingId)
    {
        var query = new GetMediaByBookkeepingIdQuery { BookkeepingId = bookkeepingId };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetMediaByBookkeepingIdResult>(
            true,
            "Files retrieved successfully",
            result));
    }

    /// <summary>
    /// Delete a file
    /// </summary>
    [HttpDelete("files/{fileId}")]
    public async Task<ActionResult<BaseResponse<object>>> DeleteFile(Guid fileId)
    {
        var command = new DeleteMediaCommand
        {
            Id = fileId,
            IpAddress = _userIpAccessor.GetUserIp()
        };
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            "File deleted successfully",
            null));
    }

    /// <summary>
    /// Mark an expense as tax deductible (Tax Expert/Admin only)
    /// </summary>
    [HttpPatch("{bookkeepingId}/mark-deductible")]
    public async Task<ActionResult<BaseResponse<object>>> MarkAsDeductible(
        Guid bookkeepingId,
        [FromBody] MarkDeductibleRequest request)
    {
        var command = new MarkExpenseAsDeductibleCommand
        {
            BookkeepingId = bookkeepingId,
            IsDeductible = request.IsDeductible,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            $"Expense marked as {(request.IsDeductible ? "deductible" : "non-deductible")}{Environment.NewLine}",
            null));
    }

    /// <summary>
    /// Mark a bookkeeping record as reconciled (Tax Expert/Admin only)
    /// </summary>
    [HttpPatch("{bookkeepingId}/reconcile")]
    public async Task<ActionResult<BaseResponse<object>>> ReconcileBookkeeping(
        Guid bookkeepingId,
        [FromBody] ReconcileRequest request)
    {
        var command = new ReconcileBookkeepingCommand
        {
            BookkeepingId = bookkeepingId,
            IsReconciled = request.IsReconciled,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            $"Bookkeeping record marked as {(request.IsReconciled ? "reconciled" : "not reconciled")}{Environment.NewLine}",
            null));
    }

    /// <summary>
    /// Upload bank statement for reconciliation
    /// </summary>
    [HttpPost("bank-statements/upload")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BaseResponse<Application.Commands.BankStatements.UploadBankStatementResult>>> UploadBankStatement(
    [FromForm] UploadBankStatementRequest request)
    {
        var command = new Application.Commands.BankStatements.UploadBankStatementCommand
        {
            TaxFilingCaseId = request.TaxFilingCaseId,
            Month = request.Month,
            Year = request.Year,
            BankName = request.BankName,
            AccountNumberLast4 = request.AccountNumberLast4,
            FileStream = request.File.OpenReadStream(),
            FileName = request.File.FileName,
            FileSizeInBytes = request.File.Length,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<Application.Commands.BankStatements.UploadBankStatementResult>(
            true,
            "Bank statement uploaded successfully",
            result));
    }

    /// <summary>
    /// Get all bank statements for a tax filing case
    /// </summary>
    [HttpGet("bank-statements/tax-filing-case/{taxFilingCaseId}")]
    public async Task<ActionResult<BaseResponse<List<BankStatementDto>>>> GetBankStatements(Guid taxFilingCaseId)
    {
        // TODO: Create GetBankStatementsByTaxFilingCaseQuery
        return Ok(new BaseResponse<List<BankStatementDto>>(
            true,
            "Bank statements retrieved successfully (Not yet implemented)",
            new List<BankStatementDto>()));
        }
}

public class UploadBankStatementRequest
{
    public Guid TaxFilingCaseId { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public string BankName { get; set; }
    public string? AccountNumberLast4 { get; set; }
    public IFormFile File { get; set; }
}

public class BankStatementDto
{
    public Guid Id { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public string BankName { get; set; }
    public string FileUrl { get; set; }
    public bool? IsReconciled { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MarkDeductibleRequest
{
    public bool IsDeductible { get; set; }
}

public class ReconcileRequest
{
    public bool IsReconciled { get; set; }
}

public class CreateBookkeepingRequest
{
    public Guid TaxFilingCaseId { get; set; }

    public Domain.Enums.BookkeepingType BookkeepingType { get; set; }

    public string Category { get; set; }

    public string? Description { get; set; }

    public decimal SubtotalAmount { get; set; }

    public decimal VATAmount { get; set; }

    public string Currency { get; set; } = "NGN";

    public DateTime TransactionDate { get; set; }

    public string? SourceOfIncome { get; set; }

    public string? CountryOfIncomeSource { get; set; }

    public IFormFile? File { get; set; } // Optional file upload
}
