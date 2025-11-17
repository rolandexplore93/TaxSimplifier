using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WaitlistController(ILogger<UserController> logger, ApplicationDbContext _dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<WaitlistDB>>> GetWaitlist()
    {
        return await _dbContext.Waitlists.ToListAsync();
    }

    //[HttpGet("{id}")]
    //public async Task<ActionResult<WaitlistDB>> GetWaitlist(int id)
    //{
    //    return await _dbContext.Waitlists.FirstOrDefaultAsync(x => x.Id == id);
    //}

    //[HttpPost]
    //public async Task<ActionResult> CreateWaitlist([FromBody] WaitlistDB waitlist)
    //{
    //    if (waitlist == null)
    //    {
    //        return BadRequest();
    //    }

    //    await _dbContext.Waitlists.AddAsync(waitlist);
    //    await _dbContext.SaveChangesAsync();

    //    return CreatedAtAction(nameof(GetWaitlist), new { id = waitlist.Id }, waitlist);
    //}
}
