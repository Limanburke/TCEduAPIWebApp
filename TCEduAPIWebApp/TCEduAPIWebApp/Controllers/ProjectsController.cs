using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TCEduAPIWebApp.Data;
using TCEduAPIWebApp.Models;
using TCEduAPIWebApp.Models.Enums;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly TCEduDbContext _context;
    private readonly UserManager<User> _userManager;
    public ProjectsController(TCEduDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: api/Project
    [HttpGet]
    public async Task<IActionResult> GetProjects(string? searchQuery)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var query = _context.Projects.AsQueryable();
        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            query = query.Where(p => p.Name.Contains(searchQuery));
        }

        var projectsWithRoles = await query.Select(p => new
        {
            p.Id,
            name = p.Name,
            p.Description,
            role = _context.UserProjects.Where(up => up.ProjectId == p.Id && up.UserId == userId).Select(up => up.Role.ToString())
                                                                                                 .FirstOrDefault()
        }).ToListAsync();

        return Ok(projectsWithRoles);
    }

    // GET: api/Project/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Project>> GetProject(int id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null)
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var project = await _context.Projects.Where(p => p.Id == id).Select(p => new
        {
            p.Id,
            name = p.Name,
            p.Description,
            role = _context.UserProjects.Where(up => up.ProjectId == p.Id && up.UserId == userId).Select(up => up.Role.ToString())
                                                                                                 .FirstOrDefault()
        }).FirstOrDefaultAsync();

        if (project == null)
        {
            return NotFound();
        }

        return Ok(project);
    }

    [HttpGet("{projectId}/statistics")]
    public async Task<IActionResult> GetProjectStatistics(int projectId)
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
            return StatusCode(403, new { message = "Only project members can view statistics" });
        }

        var totalMembers = await _context.UserProjects.CountAsync(up => up.ProjectId == projectId);
        var totalStories = await _context.UserStories.CountAsync(us => us.ProjectId == projectId);

        var totalTestCases = await _context.TestCases.Include(tc => tc.UserStory)
                                                     .CountAsync(tc => tc.UserStory.ProjectId == projectId);

        var storiesWithTestsCount = await _context.UserStories
                                                  .Where(us => us.ProjectId == projectId && us.TestCases.Any()).CountAsync();

        double coveragePercentage = totalStories == 0 ? 0 : Math.Round((double)storiesWithTestsCount / totalStories * 100, 2);

        var statistics = new
        {
            projectId = projectId,
            teamStatistics = new
            {
                totalMembers = totalMembers,
                totalUserStories = totalStories,
                totalTestCases = totalTestCases
            },
            coverageAnalysis = new
            {
                coveredStories = storiesWithTestsCount,
                uncoveredStories = totalStories - storiesWithTestsCount,
                coveragePercentage = $"{coveragePercentage}%"
            }
        };

        return Ok(statistics);
    }

    [HttpGet("{projectId}/members")]
    public async Task<IActionResult> GetProjectMembers(int projectId)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        {
            return Unauthorized(); 
        }
        var currentUserId = int.Parse(userIdString);

        var projectExists = await _context.Projects.AnyAsync(p => p.Id == projectId);
        if (!projectExists)
        {
            return NotFound(new { message = "Project not found" });
        }

        var isMember = await _context.UserProjects.AnyAsync(up => up.ProjectId == projectId && up.UserId == currentUserId);

        if (!isMember)
        {
            return StatusCode(403, new { message = "Only project members can view the team list" });
        }

        var members = await _context.UserProjects.Where(up => up.ProjectId == projectId).Include(up => up.User)
            .Select(up => new
            {
                id = up.User.Id,
                email = up.User.Email,
                role = up.Role.ToString()
            })
            .ToListAsync();

        return Ok(members);
    }

    // PUT: api/Project/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutProject(int id, Project projectUpdate)
    {
        if (id != projectUpdate.Id)
        {
            return BadRequest(new { message = "Project ID mismatch" });
        }

        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized(); 
        }
        var userId = int.Parse(userIdString);

        var isMentor = await _context.UserProjects
                                     .AnyAsync(up => up.ProjectId == id && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can edit project details" });
        }

        var existingProject = await _context.Projects.FindAsync(id);
        if (existingProject == null)
        {
            return NotFound(new { message = "Project not found" });
        }

        existingProject.Name = projectUpdate.Name;
        existingProject.Description = projectUpdate.Description;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!ProjectExists(id)) 
            {
                return NotFound();
            }
            else throw;
        }

        return NoContent();
    }

    // POST: api/Project
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    //[HttpPost]
    [HttpPost]
    public async Task<ActionResult<Project>> PostProject(Project project)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized(); 
        }
        var userId = int.Parse(userIdString);

        project.CreatedAt = DateTime.UtcNow;

        _context.Projects.Add(project);

        var userProject = new UserProject
        {
            UserId = userId,
            Project = project,
            Role = ProjectRole.QAMentor
        };

        _context.UserProjects.Add(userProject);

        await _context.SaveChangesAsync();

        return CreatedAtAction("GetProject", new { id = project.Id }, project);
    }

    // POST: api/Projects/5/leave
    [HttpPost("{projectId}/leave")]
    public async Task<IActionResult> LeaveProject(int projectId)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized(); 
        }
        var userId = int.Parse(userIdString);

        var userProject = await _context.UserProjects.FirstOrDefaultAsync(up => up.ProjectId == projectId && up.UserId == userId);

        if (userProject == null)
        {
            return BadRequest(new { message = "You are not a member of this project" });
        }

        var membersCount = await _context.UserProjects.CountAsync(up => up.ProjectId == projectId);

        if (membersCount == 1)
        {
            return BadRequest(new { message = "You are the last member. Delete the project instead of leaving" });
        }

        if (userProject.Role == ProjectRole.QAMentor)
        {
            var mentorsCount = await _context.UserProjects
                                             .CountAsync(up => up.ProjectId == projectId && up.Role == ProjectRole.QAMentor);

            if (mentorsCount == 1)
            {
                var nextMentor = await _context.UserProjects
                                               .FirstOrDefaultAsync(up => up.ProjectId == projectId && up.UserId != userId);

                if (nextMentor != null)
                {
                    nextMentor.Role = ProjectRole.QAMentor;
                }
            }
        }

        _context.UserProjects.Remove(userProject);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Successfully left the project" });
    }

    [HttpPatch("{projectId}/members/{targetUserId}/promote")]
    public async Task<IActionResult> PromoteToMentor(int projectId, int targetUserId)
    {
        var currentUserIdString = _userManager.GetUserId(User);
        if (currentUserIdString == null) 
        { 
            return Unauthorized();
        }
        var currentUserId = int.Parse(currentUserIdString);

        var isMentor = await _context.UserProjects
                       .AnyAsync(up => up.ProjectId == projectId && up.UserId == currentUserId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can promote other members" });
        }


        var targetUserProject = await _context.UserProjects
                                              .FirstOrDefaultAsync(up => up.ProjectId == projectId && up.UserId == targetUserId);

        if (targetUserProject == null)
        {
            return NotFound(new { message = "This user is not a member of the project" });
        }

        if (targetUserProject.Role == ProjectRole.QAMentor)
        {
            return BadRequest(new { message = "This user is already a QA mentor" });
        }

        targetUserProject.Role = ProjectRole.QAMentor;
        await _context.SaveChangesAsync();

        return Ok(new { message = "User successfully promoted to QA mentor" });
    }

    [HttpDelete("{projectId}/members/{userIdToKick}")]
    public async Task<IActionResult> KickMember(int projectId, int userIdToKick)
    {
        var currentUserIdString = _userManager.GetUserId(User);
        if (currentUserIdString == null) 
        { 
            return Unauthorized();
        }
        var currentUserId = int.Parse(currentUserIdString);

        if (currentUserId == userIdToKick)
        {
            return BadRequest(new { message = "You cannot kick yourself" });
        }

        var isMentor = await _context.UserProjects
                       .AnyAsync(up => up.ProjectId == projectId && up.UserId == currentUserId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can kick members from the project" });
        }

        var targetUserProject = await _context.UserProjects
                                              .FirstOrDefaultAsync(up => up.ProjectId == projectId && up.UserId == userIdToKick);

        if (targetUserProject == null)
        {
            return NotFound(new { message = "This user is not a member of the project" });
        }

        _context.UserProjects.Remove(targetUserProject);
        await _context.SaveChangesAsync();

        return Ok(new { message = "User successfully removed from the project" });
    }

    // DELETE: api/Project/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProject(int? id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var project = await _context.Projects.FindAsync(id);
        if (project == null)
        {
            return NotFound();
        }

        var isMentor = await _context.UserProjects
                                     .AnyAsync(up => up.ProjectId == id && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can delete this project" });
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool ProjectExists(int? id)
    {
        return _context.Projects.Any(e => e.Id == id);
    }
}
