using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportController(TmsDbContext context) : ControllerBase
{
    [HttpGet("active-high-gpa-count")]
    public async Task<IActionResult> GetActiveHighGpaCount()
    {
        var count = await context.Students
            .Where(s => s.IsActive && s.GPA >= 3.0m)
            .CountAsync();

        return Ok(new { ActiveHighGpaStudentsCount = count });
    }

    [HttpGet("courses-by-enrollment")]
    public async Task<IActionResult> GetCoursesByEnrollment()
    {
        var list = await context.Courses
            .Select(c => new
            {
                c.Title,
                EnrollmentCount = c.Enrollments.Count
            })
            .OrderByDescending(x => x.EnrollmentCount)
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("average-gpa-per-course")]
    public async Task<IActionResult> GetAverageGpaPerCourse()
    {
        // Added null checks to satisfy CS8602
        var list = await context.Enrollments
            .Where(e => e.Course != null && e.Student != null)
            .GroupBy(e => e.Course!.Title)
            .Select(g => new
            {
                Course = g.Key,
                AverageGPA = g.Average(e => e.Student!.GPA)
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("unenrolled-students")]
    public async Task<IActionResult> GetUnenrolledStudents()
    {
        var approachA = await context.Students
            .Where(s => !s.Enrollments.Any())
            .Select(s => s.Name)
            .ToListAsync();

        var approachB = await context.Students
            .GroupJoin(context.Enrollments,
                s => s.Id,
                e => e.StudentId,
                (s, enrollments) => new { s, enrollments })
            .SelectMany(x => x.enrollments.DefaultIfEmpty(),
                (x, e) => new { x.s, e })
            .Where(x => x.e == null)
            .Select(x => x.s.Name)
            .ToListAsync();

        return Ok(new
        {
            SubqueryPatternResult = approachA,
            LeftJoinPatternResult = approachB
        });
    }
}