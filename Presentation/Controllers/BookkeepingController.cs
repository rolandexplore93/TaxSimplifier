using Application.Commands.Bookkeeping;
using Application.Commands.Media;
using Application.DTOs.TaxReturn;
using Application.Queries.Bookkeeping;
using Application.Queries.Media;
using Domain.Enums;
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

    public BookkeepingController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get a bookkeeping record with receipts and associated bank statements
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<BaseResponse<GetBookkeepingByIdResult>>> GetById(Guid id)
    {
        var query = new GetBookkeepingByIdQuery { Id = id };
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetBookkeepingByIdResult>(true, "Bookkeeping record retrieved successfully", result));
    }

    /*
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
    */

    /// <summary>
    /// Create a new bookkeeping record (income or expense) with receipt/proof upload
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
            EntryMethod = request.EntryMethod,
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
            FileSizeInBytes = request.File?.Length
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
    [HttpPatch("{id}")]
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
            FileSizeInBytes = request.File?.Length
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
            Id = id
        };
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            "Bookkeeping record deleted successfully",
            null));
    }

    /*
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
            FileSizeInBytes = cmd.File.Length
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
            Id = fileId
        };
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            "File deleted successfully",
            null));
    }
    */

    /// <summary>
    /// Mark an expense item as tax deductible (Tax Expert/Admin only)
    /// </summary>
    [HttpPatch("items/{bookkeepingItemId}/mark-deductible")]
    public async Task<ActionResult<BaseResponse<MarkItemAsDeductibleResult>>> MarkItemAsDeductible(
        Guid bookkeepingItemId,
        [FromBody] MarkItemAsDeductibleCommand command)
    {
        command.BookkeepingItemId = bookkeepingItemId;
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
            IsReconciled = request.IsReconciled
        };

        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            $"Bookkeeping record marked as {(request.IsReconciled ? "reconciled" : "not reconciled")}",
            null));
    }

    /// <summary>
    /// Scan a receipt using AI to extract bookkeeping data.
    /// Returns extracted data for user review.
    /// </summary>
    [HttpPost("scan-receipt")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<BaseResponse<ScannedReceiptResult>>> ScanReceipt(
        [FromForm] ScanReceiptRequest request)
    {
        var command = new ScanReceiptCommand
        {
            TaxFilingCaseId = request.TaxFilingCaseId,
            BookkeepingType = request.BookkeepingType,
            FileStream = request.File.OpenReadStream(),
            FileName = request.File.FileName,
            FileSizeInBytes = request.File.Length
        };

        var result = await _mediator.Send(command);

        var message = result.IsLowConfidence
            ? "Receipt processed with low confidence. Please review carefully."
            : "Receipt processed successfully. Please review before saving.";

        return Ok(new BaseResponse<ScannedReceiptResult>(true, message, result));
    }

    /// <summary>
    /// Get VAT totals for all 12 months of a tax year
    /// </summary>
    /// <remarks>
    [HttpGet("vat-summary/year")]
    public async Task<ActionResult<BaseResponse<GetVatYearSummaryResult>>> GetVatYearSummary(
        [FromQuery] GetVatYearSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(new BaseResponse<GetVatYearSummaryResult>(true, "VAT year summary retrieved successfully", result));
    }

    /// <summary>
    /// Get VAT detail and paginated transaction rows for a specific month
    /// </summary>
    /// <remarks>
    [HttpGet("vat-summary/month")]
    public async Task<ActionResult<BaseResponse<GetVatMonthDetailResult>>> GetVatMonthDetail(
        [FromQuery] GetVatMonthDetailQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(new BaseResponse<GetVatMonthDetailResult>(true, "VAT month detail retrieved successfully", result));
    }

    /// <summary>
    /// Update VAT remittance status for a specific month of a tax filing case.
    /// </summary>
    [HttpPatch("{taxFilingCaseId}/vat-remittance")]
    public async Task<ActionResult<BaseResponse<UpdateVATRemittanceStatusResult>>> UpdateVATRemittanceStatus(
        Guid taxFilingCaseId,
        [FromBody] UpdateVATRemittanceStatusCommand command,
        CancellationToken cancellationToken)
    {
        command.TaxFilingCaseId = taxFilingCaseId;
        var result = await _mediator.Send(command, cancellationToken);
        return Ok(new BaseResponse<UpdateVATRemittanceStatusResult>(true, "VAT remittance status updated successfully", result));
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
    public BookkeepingType BookkeepingType { get; set; }

    [Required]
    public EntryMethod EntryMethod { get; set; }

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
    [MaxLength(50)]
    public string? Category { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? SubtotalAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? VATAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? TotalAmount { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string? Currency { get; set; }

    public DateTime? TransactionDate { get; set; }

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

public class ScanReceiptRequest
{
    [Required]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public BookkeepingType BookkeepingType { get; set; }

    [Required]
    public IFormFile File { get; set; } = null!;
}
