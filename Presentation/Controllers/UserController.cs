using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly ILogger<UserController> _logger;

    public UserController(ILogger<UserController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult> CreateUser()
    {
        return Ok(new BaseResponse<object>(true, "User created successfully", null));
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        return Ok(new BaseResponse<object>(true, "Users retrieved successfully", null));
    }
}
