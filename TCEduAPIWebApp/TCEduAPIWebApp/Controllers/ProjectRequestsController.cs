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
public class ProjectRequestsController : ControllerBase
{
    private readonly TCEduDbContext _context;
    private readonly UserManager<User> _userManager;

    public ProjectRequestsController(TCEduDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpPost("{projectId}/apply")]
    public async Task<IActionResult> ApplyToProject(int projectId)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var project = await _context.Projects.FindAsync(projectId);
        if (project == null)
        {
            return NotFound(new { message = "Project not found" });
        }

        var isAlreadyMember = await _context.UserProjects.AnyAsync(up => up.ProjectId == projectId && up.UserId == userId);

        if (isAlreadyMember)
        {
            return BadRequest(new { message = "You are already a member of this project" });
        }

        var request = await _context.ProjectRequests.FirstOrDefaultAsync(p => p.ProjectId == projectId && p.UserId == userId);

        if (request != null)
        {
            if (request.Status == RequestStatus.Pending)
            {
                return BadRequest(new { message = "You have already sent a request to this project" });
            }
            else if (request.Status == RequestStatus.Rejected)
            {
                return BadRequest(new { message = "Your request has been denied" });
            }
            else if (request.Status == RequestStatus.Approved)
            {
                request.Status = RequestStatus.Pending;
                request.CreatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return Ok(new { message = $"Successfully reapplied to the project: {project.Name}" });
            }
        }

        var newRequest = new ProjectRequest
        {
            ProjectId = projectId,
            UserId = userId,
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.ProjectRequests.Add(newRequest);
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Successfully applied to the project: {project.Name}" });
    }

    [HttpGet("project/{projectId}")]
    public async Task<ActionResult<IEnumerable<ProjectRequest>>> GetProjectRequests(int projectId)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var project = await _context.Projects.FindAsync(projectId);
        if (project == null)
        {
            return NotFound(new { message = "Project not found" });
        }

        var isMentor = await _context.UserProjects
                             .AnyAsync(up => up.ProjectId == projectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can view project requests" });
        }

        var projectRequests = await _context.ProjectRequests.Include(pr => pr.User)
                                                            .Where(pr => pr.ProjectId == projectId).ToListAsync();

        return projectRequests;
    }

    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<ProjectRequest>>> GetMyRequests()
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var myRequests = await _context.ProjectRequests.Include(pr => pr.Project).Where(pr => pr.UserId == userId).ToListAsync();

        return myRequests;
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusDto dto)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized(); 
        }
        var userId = int.Parse(userIdString);

        var request = await _context.ProjectRequests.FindAsync(id);
        if (request == null)
        {
            return NotFound(new { message = "Request not found" });
        }

        var isMentor = await _context.UserProjects
                       .AnyAsync(up => up.ProjectId == request.ProjectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can change request status" });
        }

        if (string.IsNullOrWhiteSpace(dto.Status) || !Enum.TryParse<RequestStatus>(dto.Status, true, out var newStatus))
        {
            return BadRequest(new { message = $"Status must be one of: {string.Join(", ", Enum.GetNames(typeof(RequestStatus)))}" });
        }

        request.Status = newStatus;

        if (newStatus == RequestStatus.Approved)
        {
            var alreadyInProject = await _context.UserProjects
                                         .AnyAsync(up => up.ProjectId == request.ProjectId && up.UserId == request.UserId);

            if (!alreadyInProject)
            {
                var newMember = new UserProject
                {
                    ProjectId = request.ProjectId,
                    UserId = request.UserId,
                    Role = ProjectRole.JuniorQA
                };
                _context.UserProjects.Add(newMember);
            }
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = $"Request status successfully updated to {newStatus}" });
    }

    // DELETE: api/ProjectRequest/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProjectRequest(int? id)
    {
        var projectrequest = await _context.ProjectRequests.FindAsync(id);
        if (projectrequest == null)
        {
            return NotFound("Request not found");
        }

        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized(); 
        }
        var userId = int.Parse(userIdString);

        var isMentor = await _context.UserProjects
                             .AnyAsync(up => up.ProjectId == projectrequest.ProjectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if(isMentor)
        {
            _context.ProjectRequests.Remove(projectrequest);
            await _context.SaveChangesAsync();
        }
        else 
        {
            if (projectrequest.UserId != userId)
            {
                return StatusCode(403, new { message = "Only QA mentors can delete other project requests" });
            }

            _context.ProjectRequests.Remove(projectrequest);
            await _context.SaveChangesAsync();
        }

        return NoContent();
    }

    public class UpdateStatusDto
    {
        public string? Status { get; set; }
    }
}
