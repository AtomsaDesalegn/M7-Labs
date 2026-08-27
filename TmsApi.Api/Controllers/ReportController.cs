using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/reports")]
[Tags("Reports")]
[Produces("application/json")]
public class ReportController(TmsDbContext context) : ControllerBase
{
    [HttpGet("active-high-gpa-count")]
    [EndpointSummary("Get active high-GPA student count")]
    [EndpointDescription("Retrieves the total count of active students who maintain a GPA of 3.0 or higher.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveHighGpaCount(CancellationToken ct = default)
    {
        var count = await context.Students
            .Where(s => s.IsActive && s.GPA >= 3.0m)
            .CountAsync(ct);

        return Ok(new { ActiveHighGpaStudentsCount = count });
    }

    [HttpGet("courses-by-enrollment")]
    [EndpointSummary("List courses ordered by enrollment")]
    [EndpointDescription("Retrieves all courses sorted in descending order based on their total enrollment numbers.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCoursesByEnrollment(CancellationToken ct = default)
    {
        var list = await context.Courses
            .Select(c => new
            {
                c.Title,
                EnrollmentCount = c.Enrollments.Count
            })
            .OrderByDescending(x => x.EnrollmentCount)
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpGet("average-gpa-per-course")]
    [EndpointSummary("Get average GPA per course")]
    [EndpointDescription("Calculates and returns the average student GPA grouped by each individual course title.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAverageGpaPerCourse(CancellationToken ct = default)
    {
        var list = await context.Enrollments
            .Where(e => e.Course != null && e.Student != null)
            .GroupBy(e => e.Course!.Title)
            .Select(g => new
            {
                Course = g.Key,
                AverageGPA = g.Average(e => e.Student!.GPA)
            })
            .ToListAsync(ct);

        return Ok(list);
    }

    [HttpGet("unenrolled-students")]
    [EndpointSummary("List unenrolled students")]
    [EndpointDescription("Identifies students who are not currently enrolled in any courses using both subquery and left-join approaches.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnenrolledStudents(CancellationToken ct = default)
    {
        var approachA = await context.Students
            .Where(s => !s.Enrollments.Any())
            .Select(s => s.Name)
            .ToListAsync(ct);

        var approachB = await context.Students
            .GroupJoin(context.Enrollments,
                s => s.Id,
                e => e.StudentId,
                (s, enrollments) => new { s, enrollments })
            .SelectMany(x => x.enrollments.DefaultIfEmpty(),
                (x, e) => new { x.s, e })
            .Where(x => x.e == null)
            .Select(x => x.s.Name)
            .ToListAsync(ct);

        return Ok(new
        {
            SubqueryPatternResult = approachA,
            LeftJoinPatternResult = approachB
        });
    }
}