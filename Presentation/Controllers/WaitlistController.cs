using Application.Commands.Waitlists;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using Presentation.DTO.Waitlists;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WaitlistController : ControllerBase
{
    private readonly ILogger<UserController> _logger;
    private readonly IMapper _mapper;
    private readonly IMediator Mediator;

    public WaitlistController(ILogger<UserController> logger, IMapper mapper, IMediator mediator)
    {
        _logger = logger;
        _mapper = mapper;
        Mediator = mediator;
    }

    [HttpPost("join")]
    public async Task<ActionResult<BaseResponse<object>>> CreateWaitlist([FromBody]CreateWaitlistRequest request)
    {
        var command = _mapper.Map<CreateWaitlistCommand>(request);
        var isSuccess = await Mediator.Send(command);
        var response = new BaseResponse<object>(isSuccess, isSuccess ? "Thank you for joining our waitlist. We will be in touch!" : "Unable to add email to waitlist. Please contact support.", null);
        return Ok(response);
    }
}
