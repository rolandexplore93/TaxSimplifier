using Application.Commands.Waitlists;
using AutoMapper;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Presentation.DTO.Common;
using Presentation.DTO.Waitlists;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WaitlistController(ILogger<UserController> logger, IMapper _mapper, IMediator Mediator) : ControllerBase
{
    //[HttpGet]
    //public async Task<ActionResult<IEnumerable<WaitlistDB>>> GetWaitlist()
    //{
        
    //}

    //[HttpGet("{id}")]
    //public async Task<ActionResult<WaitlistDB>> GetWaitlist(int id)
    //{
       
    //}

    [HttpPost]
    public async Task<ActionResult<BaseResponse<string>>> CreateWaitlist(CreateWaitlistDTO request)
    {
        var command = _mapper.Map<CreateWaitlistCommand>(request);
        var waitlistId = await Mediator.Send(command);
        var response = new BaseResponse<string>(true, "Waitlist entry created successfully.", waitlistId.ToString());

        return Ok(response);
    }
}
