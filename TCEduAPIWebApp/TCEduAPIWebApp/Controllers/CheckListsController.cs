using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TCEduAPIWebApp.Data;
using TCEduAPIWebApp.Models;
using TCEduAPIWebApp.Models.Enums;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class CheckListsController : ControllerBase
{
    private readonly TCEduDbContext _context;
    private readonly UserManager<User> _userManager;
    public CheckListsController(TCEduDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: api/CheckList
    [HttpGet("project/{projectId}")]
    public async Task<ActionResult<IEnumerable<CheckList>>> GetProjectCheckList(int projectId)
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
            return StatusCode(403, new { message = "Only project members can view check lists" });
        }

        var checkLists = await _context.CheckLists.Include(tc => tc.UserStory)
                                                  .Where(tc => tc.UserStory.ProjectId == projectId)
                                                  .ToListAsync();

        return Ok(checkLists);
    }

    // GET: api/CheckList/5
    [HttpGet("{id}")]
    public async Task<ActionResult<CheckList>> GetCheckList(int id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null)
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var checklist = await _context.CheckLists.Include(tc => tc.UserStory).FirstOrDefaultAsync(tc => tc.Id == id);

        if (checklist == null)
        {
            return NotFound(new { message = "Check list not found" });
        }

        var isMember = await _context.UserProjects.AnyAsync(up => up.ProjectId == checklist.UserStory.ProjectId && up.UserId == userId);

        if (!isMember)
        {
            return StatusCode(403, new { message = "Only project members can view check lists" });
        }

        return checklist;
    }

    // PUT: api/CheckList/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutCheckList(int? id, CheckList checklist)
    {
        if (id != checklist.Id)
        {
            return BadRequest(new { message = "Check list ID mismatch" });
        }

        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null)
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var existingCheckList = await _context.CheckLists.Include(tc => tc.UserStory).FirstOrDefaultAsync(tc => tc.Id == id);

        if (existingCheckList == null)
        {
            return NotFound(new { message = "Check list not found" });
        }

        var userProject = await _context.UserProjects
                          .FirstOrDefaultAsync(up => up.ProjectId == existingCheckList.UserStory.ProjectId && up.UserId == userId);

        if (userProject == null)
        {
            return StatusCode(403, new { message = "You are not a member of this project" });
        }

        if (userProject.Role != ProjectRole.QAMentor && existingCheckList.UserStory.AssigneeId != userId)
        {
            return StatusCode(403, new { message = "Only QA mentors or the assignee of the user story can edit this check list" });
        }

        existingCheckList.Title = checklist.Title;
        existingCheckList.Tasks = checklist.Tasks;


        await _context.SaveChangesAsync();
        return NoContent();
    }

    // POST: api/CheckList
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<CheckList>> PostCheckList(CheckList checklist)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null)
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var userStory = await _context.UserStories.FirstOrDefaultAsync(u => u.Id == checklist.UserStoryId);
        if (userStory == null)
        {
            return NotFound(new { message = "User story not found" });
        }

        var userProject = await _context.UserProjects
                                        .FirstOrDefaultAsync(up => up.ProjectId == userStory.ProjectId && up.UserId == userId);

        if (userProject == null)
        {
            return StatusCode(403, new { message = "Only project members can create check lists" });
        }

        if (userProject.Role != ProjectRole.QAMentor && userStory.AssigneeId != userId)
        {
            return StatusCode(403, new { message = "Only QA mentors or the assignee of this user story can create check lists for it" });
        }

        _context.CheckLists.Add(checklist);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetCheckList", new { id = checklist.Id }, checklist);
    }

    // DELETE: api/CheckList/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCheckList(int? id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null)
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var existingCheckList = await _context.CheckLists.Include(tc => tc.UserStory).FirstOrDefaultAsync(tc => tc.Id == id);

        if (existingCheckList == null)
        {
            return NotFound();
        }

        var userProject = await _context.UserProjects
                          .FirstOrDefaultAsync(up => up.ProjectId == existingCheckList.UserStory.ProjectId && up.UserId == userId);

        if (userProject == null)
        {
            return StatusCode(403, new { message = "Only project members can delete check lists" });
        }

        if (userProject.Role != ProjectRole.QAMentor && existingCheckList.UserStory.AssigneeId != userId)
        {
            return StatusCode(403, new { message = "Only QA mentors or the assignee of the user story can delete this check list" });
        }

        _context.CheckLists.Remove(existingCheckList);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
