using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TCEduAPIWebApp.Data;
using TCEduAPIWebApp.Models;
using TCEduAPIWebApp.Models.Enums;
using TCEduAPIWebApp.Services;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class TestCasesController : ControllerBase
{
    private readonly TCEduDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly IDataPortServiceFactory<TestCase> _exportFactory;
    public TestCasesController(TCEduDbContext context, UserManager<User> userManager, IDataPortServiceFactory<TestCase> exportFactory)
    {
        _context = context;
        _userManager = userManager;
        _exportFactory = exportFactory;
    }

    [HttpGet("project/{projectId}/export")]
    public async Task<IActionResult> ExportProjectTestCases(int projectId, CancellationToken cancellationToken)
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
            return StatusCode(403, new { message = "Only project members can export test cases" });
        }

        var testCases = await _context.TestCases.Include(tc => tc.UserStory).Where(tc => tc.UserStory.ProjectId == projectId)
                                      .ToListAsync(cancellationToken);

        if (!testCases.Any())
        {
            return NotFound(new { message = "No test cases found" });
        }

        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var exportService = _exportFactory.GetExportService(contentType);

        using var memoryStream = new MemoryStream();
        await exportService.WriteToAsync(memoryStream, testCases, cancellationToken);
        memoryStream.Position = 0;

        return File(memoryStream.ToArray(), contentType, $"Project_{projectId}_TestCases_{DateTime.UtcNow:dd_MM_yyyy}.xlsx");
    }

    // GET: api/TestCase
    [HttpGet("project/{projectId}")]
    public async Task<ActionResult<IEnumerable<TestCase>>> GetProjectTestCases(int projectId)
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
            return StatusCode(403, new { message = "Only project members can view test cases" });
        }

        var testCases = await _context.TestCases.Include(tc => tc.UserStory)
                                                .Where(tc => tc.UserStory.ProjectId == projectId)
                                                .ToListAsync();

        return Ok(testCases);
    }

    // GET: api/TestCase/5
    [HttpGet("{id}")]
    public async Task<ActionResult<TestCase>> GetTestCase(int id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null)
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var testcase = await _context.TestCases.Include(tc => tc.UserStory).FirstOrDefaultAsync(tc => tc.Id == id);

        if (testcase == null)
        {
            return NotFound(new { message = "Test case not found" });
        }

        var isMember = await _context.UserProjects.AnyAsync(up => up.ProjectId == testcase.UserStory.ProjectId && up.UserId == userId);

        if (!isMember)
        {
            return StatusCode(403, new { message = "Only project members can view test cases" });
        }

        return Ok(testcase);
    }

    // PUT: api/TestCase/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutTestCase(int id, TestCase testcaseUpdate)
    {
        if (id != testcaseUpdate.Id) 
        { 
            return BadRequest(new { message = "Test case ID mismatch" });
        }

        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized(); 
        }
        var userId = int.Parse(userIdString);

        var existingTestCase = await _context.TestCases.Include(tc => tc.UserStory).FirstOrDefaultAsync(tc => tc.Id == id);

        if (existingTestCase == null) 
        { 
            return NotFound(new { message = "Test case not found" });
        }


        var userProject = await _context.UserProjects
                          .FirstOrDefaultAsync(up => up.ProjectId == existingTestCase.UserStory.ProjectId && up.UserId == userId);

        if (userProject == null) 
        { 
            return StatusCode(403, new { message = "You are not a member of this project" });
        }

        if (userProject.Role != ProjectRole.QAMentor && existingTestCase.UserStory.AssigneeId != userId)
        {
            return StatusCode(403, new { message = "Only QA mentors or the assignee of the user story can edit this test case" });
        }

        existingTestCase.Title = testcaseUpdate.Title;
        existingTestCase.Description = testcaseUpdate.Description;
        existingTestCase.Steps = testcaseUpdate.Steps;
        existingTestCase.ExpectedResult = testcaseUpdate.ExpectedResult;
        existingTestCase.Priority = testcaseUpdate.Priority;
        existingTestCase.Severity = testcaseUpdate.Severity;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateTestCaseStatus(int id, UpdateTestCaseStatusDto dto)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var existingTestCase = await _context.TestCases.Include(tc => tc.UserStory).FirstOrDefaultAsync(tc => tc.Id == id);

        if (existingTestCase == null) 
        { 
            return NotFound(new { message = "Test case not found" });
        }


        var isMentor = await _context.UserProjects.AnyAsync(up => up.ProjectId == existingTestCase.UserStory.ProjectId 
                                                            && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        var isAssignee = existingTestCase.UserStory.AssigneeId == userId;

        if (string.IsNullOrWhiteSpace(dto.Status) || !Enum.TryParse<TestCaseStatus>(dto.Status, true, out var newStatus))
        {
            return BadRequest(new { message = "Invalid status" });
        }

        if (!isMentor)
        {
            if (!isAssignee) 
            { 
                return StatusCode(403, new { message = "You don't have permission to change this status" });
            }

            if (newStatus != TestCaseStatus.InReview)
            {
                return StatusCode(403, new { message = "Assignees can only change status to 'InReview'" });
            }
        }

        existingTestCase.Status = newStatus;
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Test case status successfully updated to {newStatus}" });
    }

    // POST: api/TestCase
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<TestCase>> PostTestCase(TestCase testcase)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var userStory = await _context.UserStories.FirstOrDefaultAsync(u => u.Id == testcase.UserStoryId);
        if (userStory == null) 
        { 
            return NotFound(new { message = "User story not found" });
        }

        var userProject = await _context.UserProjects
                                        .FirstOrDefaultAsync(up => up.ProjectId == userStory.ProjectId && up.UserId == userId);

        if (userProject == null) 
        { 
            return StatusCode(403, new { message = "Only project members can create test cases" });
        }

        if (userProject.Role != ProjectRole.QAMentor && userStory.AssigneeId != userId)
        {
            return StatusCode(403, new { message = "Only QA mentors or the assignee of this user story can create test cases for it" });
        }

        _context.TestCases.Add(testcase);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetTestCase", new { id = testcase.Id }, testcase);
    }

    // DELETE: api/TestCase/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTestCase(int id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var existingTestCase = await _context.TestCases.Include(tc => tc.UserStory).FirstOrDefaultAsync(tc => tc.Id == id);

        if (existingTestCase == null)
        { 
            return NotFound();
        }

        var userProject = await _context.UserProjects
                          .FirstOrDefaultAsync(up => up.ProjectId == existingTestCase.UserStory.ProjectId && up.UserId == userId);

        if (userProject == null) 
        { 
            return StatusCode(403, new { message = "Only project members can delete test cases" });
        }

        if (userProject.Role != ProjectRole.QAMentor && existingTestCase.UserStory.AssigneeId != userId)
        {
            return StatusCode(403, new { message = "Only QA mentors or the assignee of the user story can delete this test case" });
        }

        _context.TestCases.Remove(existingTestCase);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    public class UpdateTestCaseStatusDto
    {
        public string? Status { get; set; }
    }
}
