using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TCEduAPIWebApp.Data;
using TCEduAPIWebApp.Models;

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

    // GET: api/Submission
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Submission>>> GetSubmission()
    {
        return await _context.Submissions.ToListAsync();
    }

    // GET: api/Submission/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Submission>> GetSubmission(int id)
    {
        var submission = await _context.Submissions.FindAsync(id);

        if (submission == null)
        {
            return NotFound();
        }

        return submission;
    }

    // PUT: api/Submission/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutSubmission(int? id, Submission submission)
    {
        if (id != submission.Id)
        {
            return BadRequest();
        }

        _context.Entry(submission).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!SubmissionExists(id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
    }

    // POST: api/Submission
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<Submission>> PostSubmission(Submission submission)
    {
        _context.Submissions.Add(submission);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetSubmission", new { id = submission.Id }, submission);
    }

    // DELETE: api/Submission/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSubmission(int? id)
    {
        var submission = await _context.Submissions.FindAsync(id);
        if (submission == null)
        {
            return NotFound();
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool SubmissionExists(int? id)
    {
        return _context.Submissions.Any(e => e.Id == id);
    }
}
