using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly ILogger<UserController> _logger;

        public UserController(ILogger<UserController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetWaitlist()
        {
            return Ok("All users retrived");
        }

        [HttpPost]
        public async Task<IActionResult> AddWaitlist()
        {
            return Ok("Done");
        }
    }
}
