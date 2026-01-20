using Application.Commands.Bookkeeping;
using Application.Commands.Media;
using Application.DTOs.TaxReturn;
using Application.Queries.Bookkeeping;
using Application.Queries.Media;
using Application.Services.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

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
    public async Task<ActionResult<BaseResponse<BookkeepingResult>>> Create(
        [FromForm] CreateBookkeepingRequest request)
    {
        var items = ParseBookkeepingItems(request.Items);

        var command = new CreateBookkeepingCommand
        {
            TaxFilingCaseId = request.TaxFilingCaseId,
            BookkeepingType = request.BookkeepingType,
            Category = request.Category,
            Description = request.Description,
            SubtotalAmount = request.SubtotalAmount,
            VATAmount = request.VATAmount,
            TotalAmount = request.TotalAmount,
            Currency = request.Currency,
            TransactionDate = request.TransactionDate,
            SourceOfIncome = request.SourceOfIncome,
            CountryOfIncomeSource = request.CountryOfIncomeSource,
            NumberOfItems = request.NumberOfItems,
            Items = items,
            FileStream = request.File?.OpenReadStream(),
            FileName = request.File?.FileName,
            FileSizeInBytes = request.File?.Length,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<BookkeepingResult>(
            true,
            result.IsFileUploaded
                ? "Bookkeeping record created"
                : "Bookkeeping record created without receipt",
            result));
    }

    /// <summary>
    /// Update an existing bookkeeping record with optional file replacement
    /// </summary>
    [HttpPut("{id}")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BaseResponse<BookkeepingResult>>> Update(
        Guid id,
        [FromForm] UpdateBookkeepingRequest request)
    {
        var items = ParseBookkeepingItems(request.Items);

        var command = new UpdateBookkeepingCommand
        {
            Id = id,
            Category = request.Category,
            Description = request.Description,
            SubtotalAmount = request.SubtotalAmount,
            VATAmount = request.VATAmount,
            TotalAmount = request.TotalAmount,
            Currency = request.Currency,
            TransactionDate = request.TransactionDate,
            SourceOfIncome = request.SourceOfIncome,
            CountryOfIncomeSource = request.CountryOfIncomeSource,
            NumberOfItems = request.NumberOfItems,
            Items = items,
            FileStream = request.File?.OpenReadStream(),
            FileName = request.File?.FileName,
            FileSizeInBytes = request.File?.Length,
            IpAddress = _userIpAccessor.GetUserIp()
        };

        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<BookkeepingResult>(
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
    /// Mark an expense item as tax deductible (Tax Expert/Admin only)
    /// </summary>
    [HttpPatch("items/{bookkeepingItemId}/mark-deductible")]
    public async Task<ActionResult<BaseResponse<MarkItemAsDeductibleResult>>> MarkItemAsDeductible(
        Guid bookkeepingItemId,
        [FromBody] MarkItemAsDeductibleCommand command)
    {
        command.BookkeepingItemId = bookkeepingItemId;
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<MarkItemAsDeductibleResult>(
            true,
            $"Item marked as {(command.IsDeductible ? "deductible" : "non-deductible")}",
            result));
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
            $"Bookkeeping record marked as {(request.IsReconciled ? "reconciled" : "not reconciled")}",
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

    private static List<BookkeepingItemInput>? ParseBookkeepingItems(string? itemsJson)
    {
        if (string.IsNullOrWhiteSpace(itemsJson))
            return null;

        var json = itemsJson.Trim();

        // Remove surrounding quotes if present (Swagger sometimes wraps the JSON string)
        if (json.StartsWith("\"") && json.EndsWith("\""))
        {
            json = json[1..^1];
        }

        // Unescape if the JSON was double-escaped
        if (json.Contains("\\\""))
        {
            json = json.Replace("\\\"", "\"");
        }

        if (!json.StartsWith("["))
            return null;

        try
        {
            return JsonSerializer.Deserialize<List<BookkeepingItemInput>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException)
        {
            return null;
        }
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
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public Domain.Enums.BookkeepingType BookkeepingType { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal SubtotalAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal VATAmount { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal TotalAmount { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "NGN";

    [Required]
    public DateTime TransactionDate { get; set; }

    [MaxLength(100)]
    public string? SourceOfIncome { get; set; }

    [MaxLength(50)]
    public string? CountryOfIncomeSource { get; set; }

    [Range(1, int.MaxValue)]
    public int? NumberOfItems { get; set; }

    /// <summary>
    /// JSON string of items array. Example: [{"itemName":"WIFI","amount":100},{"itemName":"Airtime","amount":45}]
    /// </summary>
    public string? Items { get; set; }

    public IFormFile? File { get; set; }
}

public class UpdateBookkeepingRequest
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public Domain.Enums.BookkeepingType BookkeepingType { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal SubtotalAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal VATAmount { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal TotalAmount { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "NGN";

    [Required]
    public DateTime TransactionDate { get; set; }

    [MaxLength(100)]
    public string? SourceOfIncome { get; set; }

    [MaxLength(50)]
    public string? CountryOfIncomeSource { get; set; }

    [Range(1, int.MaxValue)]
    public int? NumberOfItems { get; set; }

    /// <summary>
    /// JSON string of items array. Example: [{"itemName":"WIFI","amount":100},{"itemName":"Airtime","amount":45}]
    /// </summary>
    public string? Items { get; set; }

    public IFormFile? File { get; set; }
}
