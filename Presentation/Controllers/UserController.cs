using Application.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using Presentation.DTO.User;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly ILogger<UserController> _logger;
    private readonly IMapper _mapper;
    private readonly IUserRepository _userRepository;

    public UserController(ILogger<UserController> logger, IMapper mapper, IUserRepository userRepository)
    {
        _logger = logger;
        _mapper = mapper;
        _userRepository = userRepository;
    }

    [HttpPost]
    public async Task<ActionResult> CreateUser(CreateUserRequestDTO request)
    {
        var user = _mapper.Map<Domain.Entities.User>(request);
        await _userRepository.CreateAsync(user);
        return Ok(new BaseResponse<object>(true, "User created successfully", null));
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _userRepository.GetAllAsync();
        var userDtos = _mapper.Map<IEnumerable<UserVM>>(users);
        return Ok(new BaseResponse<IEnumerable<UserVM>>(true, "Users retrieved successfully", userDtos));
    }
}
