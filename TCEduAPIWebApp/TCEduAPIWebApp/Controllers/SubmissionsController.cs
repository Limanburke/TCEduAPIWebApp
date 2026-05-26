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
public class SubmissionsController : ControllerBase
{
    private readonly TCEduDbContext _context;
    private readonly UserManager<User> _userManager;

    public SubmissionsController(TCEduDbContext context, UserManager<User> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("project/{projectId}")]
    public async Task<ActionResult<IEnumerable<Submission>>> GetProjectSubmissions(int projectId)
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
            return StatusCode(403, new { message = "Only project members can view submissions" });
        }

        var submissions = await _context.Submissions.Include(s => s.Author).Include(s => s.Reviewer).Include(s => s.TestCases)
                                        .Where(s => s.TestCases.Any(tc => tc.UserStory.ProjectId == projectId)).ToListAsync();

        return Ok(submissions);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Submission>> GetSubmission(int id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var submission = await _context.Submissions.Include(s => s.Author).Include(s => s.Reviewer).Include(s => s.TestCases)
                                                   .ThenInclude(tc => tc.UserStory).FirstOrDefaultAsync(s => s.Id == id);

        if (submission == null) 
        { 
            return NotFound(new { message = "Submission not found" });
        }

        var projectId = submission.TestCases.First().UserStory.ProjectId;
        var isMember = await _context.UserProjects.AnyAsync(up => up.ProjectId == projectId && up.UserId == userId);

        if (!isMember) return StatusCode(403, new { message = "Only project members can view submissions" });

        return Ok(submission);
    }

    [HttpPatch("{id}/review")]
    public async Task<IActionResult> ReviewSubmission(int id, [FromBody] ReviewRequest request)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null)
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var submission = await _context.Submissions.Include(s => s.TestCases).ThenInclude(tc => tc.UserStory)
                                                                             .FirstOrDefaultAsync(s => s.Id == id);

        if (submission == null)
        {
            return NotFound(new { message = "Submission not found" });
        }

        if (!submission.TestCases.Any())
        {
            return BadRequest(new { message = "Submission has no test cases" });
        }

        var projectId = submission.TestCases.First().UserStory.ProjectId;

        var isMentor = await _context.UserProjects
            .AnyAsync(up => up.ProjectId == projectId && up.UserId == userId && up.Role == ProjectRole.QAMentor);

        if (!isMentor)
        {
            return StatusCode(403, new { message = "Only QA mentors can review submissions" });
        }

        if (!Enum.TryParse<SubmissionStatus>(request.Status, true, out var newStatus))
        {
            return BadRequest(new { message = "Invalid status" });
        }

        submission.Status = newStatus;
        submission.Feedback = request.Feedback;
        submission.QualityScore = request.QualityScore;
        submission.ReviewerId = userId;
        submission.ReviewedAt = DateTime.UtcNow;

        var tcStatus = newStatus == SubmissionStatus.Approved ? TestCaseStatus.Approved :
                       newStatus == SubmissionStatus.NeedsRework ? TestCaseStatus.Rejected : TestCaseStatus.InReview;

        foreach (var tc in submission.TestCases)
        {
            tc.Status = tcStatus;
        }

        await _context.SaveChangesAsync();

        return Ok(new { message = $"Submission successfully {newStatus.ToString().ToLower()}" });
    }

    [HttpPost]
    public async Task<ActionResult<Submission>> CreateSubmission([FromBody] List<int> testCaseIds)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        {
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        if (testCaseIds == null || !testCaseIds.Any())
        {
            return BadRequest(new { message = "You must provide at least one test case ID" });
        }

        var testCases = await _context.TestCases.Include(tc => tc.UserStory).Where(tc => testCaseIds.Contains(tc.Id)).ToListAsync();

        if (testCases.Count != testCaseIds.Count)
        {
            return BadRequest(new { message = "One or more test cases were not found" });
        }

        var invalidTestCases = testCases.Where(tc => tc.Status == TestCaseStatus.InReview || tc.Status == TestCaseStatus.Approved)
                                        .Select(tc => new { tc.Id, tc.Title, Status = tc.Status.ToString() }).ToList();

        if (invalidTestCases.Any())
        {
            return BadRequest(new
            {
                message = "Some test cases cannot be submitted because they are already approved or under review",
                invalidTestCases
            });
        }

        var projectId = testCases.First().UserStory.ProjectId;
        if (testCases.Any(tc => tc.UserStory.ProjectId != projectId))
        {
            return BadRequest(new { message = "All test cases must belong to the same project" });
        }

        var isMember = await _context.UserProjects.AnyAsync(up => up.ProjectId == projectId && up.UserId == userId);
        if (!isMember)
        { 
            return StatusCode(403, new { message = "You are not a member of this project" });
        }

        var submission = new Submission
        {
            AuthorId = userId,
            SubmittedAt = DateTime.UtcNow,
            Status = SubmissionStatus.Pending,
        };

        _context.Submissions.Add(submission);
        await _context.SaveChangesAsync();

        foreach (var tc in testCases)
        {
            tc.SubmissionId = submission.Id;
            tc.Status = TestCaseStatus.InReview;
        }

        await _context.SaveChangesAsync();

        return Ok(new { message = "Test cases successfully submitted for review", submissionId = submission.Id });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSubmission(int id)
    {
        var userIdString = _userManager.GetUserId(User);
        if (userIdString == null) 
        { 
            return Unauthorized();
        }
        var userId = int.Parse(userIdString);

        var submission = await _context.Submissions.Include(s => s.TestCases).ThenInclude(tc => tc.UserStory)
                                                                             .FirstOrDefaultAsync(s => s.Id == id);

        if (submission == null) 
        { 
            return NotFound();
        }

        if (!submission.TestCases.Any())
        {
            _context.Submissions.Remove(submission);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        var projectId = submission.TestCases.First().UserStory.ProjectId;
        var userProject = await _context.UserProjects.FirstOrDefaultAsync(up => up.ProjectId == projectId && up.UserId == userId);

        if (userProject == null) 
        { 
            return StatusCode(403, new { message = "Not a member of this project" });
        }

        bool isMentor = userProject.Role == ProjectRole.QAMentor;
        bool isAuthorAndPending = submission.AuthorId == userId && submission.ReviewerId == null;

        if (!isMentor && !isAuthorAndPending)
        {
            return StatusCode(403, new { message = "Cannot delete a reviewed submission unless you are a mentor" });
        }

        foreach (var tc in submission.TestCases)
        {
            tc.SubmissionId = null;
            tc.Status = TestCaseStatus.Draft;
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    public class ReviewRequest
    {
        public string Status { get; set; } = null!;
        public string? Feedback { get; set; }
        public int? QualityScore { get; set; }
    }
}
