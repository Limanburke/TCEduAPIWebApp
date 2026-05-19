using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TCEduAPIWebApp.Data;
using TCEduAPIWebApp.Models;
using TCEduAPIWebApp.Models.Enums;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class UserStoriesController : ControllerBase
{
    private readonly TCEduDbContext _context;
    private readonly UserManager<User> _userManager;
    public UserStoriesController(TCEduDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: api/UserStory/5
    [HttpGet("project/{projectId}")]
    public async Task<ActionResult<IEnumerable<UserStory>>> GetProjectUserStories(int projectId)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var isMember = await _context.UserProjects.AnyAsync(up => up.ProjectId == projectId && up.UserId == userId);

        if (!isMember)
        {
            return StatusCode(403, new { message = "Only project members can view user stories" });
        }

        var stories = await _context.UserStories.Where(us => us.ProjectId == projectId).ToListAsync();

        return Ok(stories);
    }

    // PUT: api/UserStory/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutUserStory(int? id, UserStory userstory)
    {
        if (id != userstory.Id)
        {
            return BadRequest(new { message = "User story ID mismatch" });
        }

        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        {
            return Unauthorized();
        }

        var userId = int.Parse(userIdString);
        var existingStory = await _context.UserStories.FindAsync(id);
        if (existingStory == null) 
        { 
            return NotFound(new { message = "User story not found" }); 
        }

        var isMentor = await _context.UserProjects
            .AnyAsync(up => up.ProjectId == existingStory.ProjectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor) 
        { 
            return StatusCode(403, new { message = "Only QA mentors can edit user stories" }); 
        }

        existingStory.Title = userstory.Title;
        existingStory.Description = userstory.Description;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // POST: api/UserStory
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<UserStory>> PostUserStory(UserStory userstory)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var isMentor = await _context.UserProjects
            .AnyAsync(up => up.ProjectId == userstory.ProjectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can create user stories for this project" });
        }

        _context.UserStories.Add(userstory);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetProjectUserStories), new { projectId = userstory.ProjectId }, userstory);
    }

    [HttpPatch("{id}/assign/{assigneeId}")]
    public async Task<IActionResult> AssignQA(int id, int assigneeId)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var story = await _context.UserStories.FindAsync(id);
        if (story == null) 
        { 
            return NotFound(new { message = "User story not found" });
        }

        var isMentor = await _context.UserProjects
                             .AnyAsync(up => up.ProjectId == story.ProjectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor) 
        { 
            return StatusCode(403, new { message = "Only QA mentors can assign QA to user stories" });
        }

        var isAssigneeInProject = await _context.UserProjects
                                                .AnyAsync(up => up.ProjectId == story.ProjectId && up.UserId == assigneeId);

        if (!isAssigneeInProject) 
        { 
            return BadRequest(new { message = "The assigned user is not a member of this project" });
        }

        story.AssigneeId = assigneeId;
        await _context.SaveChangesAsync();

        return Ok(new { message = "QA successfully assigned to the user story" });
    }

    // DELETE: api/UserStory/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUserStory(int? id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var story = await _context.UserStories.FindAsync(id);
        if (story == null) 
        { 
            return NotFound(); 
        }

        var isMentor = await _context.UserProjects
            .AnyAsync(up => up.ProjectId == story.ProjectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor) 
        { 
            return StatusCode(403, new { message = "Only QA mentors can delete user stories" });
        }

        _context.UserStories.Remove(story);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
