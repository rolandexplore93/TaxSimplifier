using Application.Commands.Bookkeeping;
using Application.Commands.Media;
using Application.Queries.Bookkeeping;
using Application.Queries.Media;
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

    public BookkeepingController(IMediator mediator)
    {
        _mediator = mediator;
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
    /// Create a new bookkeeping record (income or expense)
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<BaseResponse<CreateBookkeepingResult>>> Create(
        [FromBody] CreateBookkeepingCommand command)
    {
        var result = await _mediator.Send(command);

        return Ok(new BaseResponse<CreateBookkeepingResult>(
            true,
            "Bookkeeping record created successfully",
            result));
    }

    /// <summary>
    /// Update an existing bookkeeping record
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<BaseResponse<object>>> Update(
        Guid id,
        [FromBody] UpdateBookkeepingCommand command)
    {
        command.Id = id;
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            "Bookkeeping record updated successfully",
            null));
    }

    /// <summary>
    /// Delete a bookkeeping record
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult<BaseResponse<object>>> Delete(Guid id)
    {
        var command = new DeleteBookkeepingCommand { Id = id };
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
         true,
        "Bookkeeping record deleted successfully",
        null));
    }

    /// <summary>
    /// Upload a file/receipt for a bookkeeping record
    /// </summary>
    //[HttpPost("upload")]
    [HttpPost("{bookkeepingId}/upload")]
    [Consumes("multipart/form-data")]
    //public async Task<ActionResult<BaseResponse<UploadMediaResult>>> UploadFile(
    //    Guid bookkeepingId,
    //    [FromForm] IFormFile file)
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
        //[Required]
        //public Guid BookkeepingId { get; set; }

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
        var command = new DeleteMediaCommand { Id = fileId };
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
            IsDeductible = request.IsDeductible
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
            IsReconciled = request.IsReconciled
        };

        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(
            true,
            $"Bookkeeping record marked as {(request.IsReconciled ? "reconciled" : "not reconciled")}{Environment.NewLine}",
            null));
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
