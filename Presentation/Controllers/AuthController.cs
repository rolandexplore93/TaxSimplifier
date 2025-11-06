using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Auth;
using Presentation.DTO.Common;
using Presentation.DTO.User;

namespace Presentation.Controllers;
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IMapper _mapper;

    public AuthController(IMediator mediator, IMapper mapper)
    {
        _mapper = mapper;
        _mediator = mediator;
    }

    [HttpPost("login")]
    public async Task<ActionResult<BaseResponse<LoginResponse>>> Login(LoginRequest request)
    {
        var userVm = new UserVM
        {
            Id = "user_id",
            UserName = "username",
            Email = "user@example.com",
            PasswordHash = null
        };

        var loginResponse = new LoginResponse
        {
            Token = "generated_token",
            TokenExpiration = DateTime.UtcNow.AddHours(10),
            User = userVm
        };
        return Ok(new BaseResponse<LoginResponse>(true, "Login successful", loginResponse));
    }
}
