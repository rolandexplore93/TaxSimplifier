using Application.Commands.ExchangeRates;
using Application.Common.Logging;
using Application.Queries.ExchangeRates;
using Application.Services.Identity;
using Authorization.Behaviors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/admin/exchange-rates")]
[Authorize(Roles = "Admin")]
public class AdminExchangeRateController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserIpAccessor _userIpAccessor;

    public AdminExchangeRateController(
        IMediator mediator,
        ILoggerManager logger,
        ICurrentUserService currentUserService,
        IUserIpAccessor userIpAccessor)
    {
        _mediator = mediator;
        _logger = logger;
        _currentUserService = currentUserService;
        _userIpAccessor = userIpAccessor;
    }

    /// <summary>
    /// Add a new CBN exchange rate (Admin only)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<AddExchangeRateResult>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BaseResponse<AddExchangeRateResult>>> AddExchangeRate([FromBody] AddExchangeRateCommand command)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        command.AdminUserId = userContext?.UserId ?? Guid.Empty;
        command.IpAddress = _userIpAccessor.GetUserIp();

        var result = await _mediator.Send(command);

        return StatusCode(StatusCodes.Status201Created,
            new BaseResponse<AddExchangeRateResult>(true, "Exchange rate added successfully", result));
    }

    /// <summary>
    /// Update an existing CBN exchange rate (Admin only)
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<object>>> UpdateExchangeRate(int id, [FromBody] UpdateExchangeRateCommand command)
    {
        command.Id = id;

        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        command.AdminUserId = userContext?.UserId ?? Guid.Empty;
        command.IpAddress = _userIpAccessor.GetUserIp();

        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(true, "Exchange rate updated successfully", null));
    }

    /// <summary>
    /// Get exchange rates with optional filtering (Admin only)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(BaseResponse<GetExchangeRatesResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<GetExchangeRatesResult>>> GetExchangeRates(
        [FromQuery] string? currencyCode,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new GetExchangeRatesQuery
        {
            CurrencyCode = currencyCode,
            StartDate = startDate,
            EndDate = endDate,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<GetExchangeRatesResult>(true, "Exchange rates retrieved successfully", result));
    }
}
