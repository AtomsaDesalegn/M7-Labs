using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/courses")]
[Produces("application/json")]
public class CoursesController(
    TmsDbContext context,
    IAuthorizationService authorizationService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [EndpointSummary("List courses with pagination")]
    [EndpointDescription("Retrieves a paginated list of all available courses along with their enrollment counts.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCourses(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var baseQuery = context.Courses.AsNoTracking();
        var totalCount = await baseQuery.CountAsync(ct);

        var items = await baseQuery
            .OrderBy(c => c.Title)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Title,
                c.MaxCapacity,
                EnrollmentCount = c.Enrollments.Count
            })
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Ok(new
        {
            items,
            totalCount,
            page,
            pageSize,
            totalPages,
            hasPrevious = page > 1,
            hasNext = page < totalPages
        });
    }

    [HttpGet("search")]
    [EnableRateLimiting("search")]
    [EndpointSummary("Search courses")]
    [EndpointDescription("Searches for courses by matching text against their title or course code.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchCourses([FromQuery] string? term, CancellationToken ct = default)
    {
        var results = await context.Courses
            .AsNoTracking()
            .Where(c => term == null || c.Title.Contains(term) || c.Code.Contains(term))
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.Code,
                c.MaxCapacity
            })
            .ToListAsync(ct);

        return Ok(results);
    }

    [HttpGet("{id:int}")]
    [EndpointSummary("Get a course by ID")]
    [EndpointDescription("Retrieves detailed information for a specific course using its unique identifier.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCourseById(int id, CancellationToken ct = default)
    {
        var course = await context.Courses
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Title,
                c.MaxCapacity,
                EnrollmentCount = c.Enrollments.Count
            })
            .FirstOrDefaultAsync(ct);

        if (course is null)
        {
            return Problem(
                title: "Course Not Found",
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Course with ID {id} was not found."
            );
        }

        return Ok(course);
    }

    [HttpPost]
    [Authorize(Roles = "Instructor,Admin")]
    [EndpointSummary("Create a new course")]
    [EndpointDescription("Creates a new course with a unique code and capacity.")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCourse([FromBody] CreateCourseRequestDto request, CancellationToken ct = default)
    {
        var codeExists = await context.Courses.AnyAsync(c => c.Code == request.Code, ct);
        if (codeExists)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Course Code Already Exists",
                Status = StatusCodes.Status409Conflict,
                Detail = $"A course with the code '{request.Code}' already exists."
            });
        }

        var course = new Course
        {
            Code = request.Code,
            Title = request.Title,
            MaxCapacity = request.MaxCapacity
        };

        context.Courses.Add(course);
        await context.SaveChangesAsync(ct);

        return CreatedAtAction(
            nameof(GetCourseById),
            new { id = course.Id, version = "1.0" },
            new
            {
                course.Id,
                course.Code,
                course.Title,
                course.MaxCapacity
            });
    }

    [HttpPost("{id:int}/enroll")]
    [Authorize(Roles = "Student,Instructor,Admin")]
    [EndpointSummary("Enroll in a course")]
    [EndpointDescription("Enrolls the current student into a specific course.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Enroll(int id, CancellationToken ct = default)
    {
        var course = await context.Courses
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (course is null)
        {
            return Problem(
                title: "Course Not Found",
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Course with ID {id} was not found."
            );
        }

        var registrationNumber = User.FindFirst("RegistrationNumber")?.Value
                                    ?? User.FindFirst(c => c.Type.EndsWith("RegistrationNumber"))?.Value
                                    ?? User.FindFirst(ClaimTypes.Name)?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.Identity?.Name;

        if (string.IsNullOrEmpty(registrationNumber))
        {
            return Unauthorized();
        }

        var student = await context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.RegistrationNumber == registrationNumber, ct);

        if (student is null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Student Profile Not Found",
                Status = StatusCodes.Status400BadRequest,
                Detail = "No student record is associated with this login account."
            });
        }

        var alreadyEnrolled = course.Enrollments.Any(e => e.StudentId == student.Id);
        if (alreadyEnrolled)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Already Enrolled",
                Status = StatusCodes.Status400BadRequest,
                Detail = "You are already enrolled in this course."
            });
        }

        if (course.Enrollments.Count >= course.MaxCapacity)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Course Full",
                Status = StatusCodes.Status400BadRequest,
                Detail = "This course has reached its maximum capacity."
            });
        }

        var enrollment = new Enrollment
        {
            CourseId = id,
            StudentId = student.Id,
            Status = EnrollmentStatus.Pending
        };

        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync(ct);

        return Ok(new { message = "Successfully enrolled in the course." });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Instructor,Admin")]
    [EndpointSummary("Update a course")]
    [EndpointDescription("Updates an existing course. Requires ownership or Admin privileges.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCourse(int id, [FromBody] UpdateCourseDto dto, CancellationToken ct = default)
    {
        var course = await context.Courses.FindAsync([id], ct);
        if (course is null)
        {
            return Problem(
                title: "Course Not Found",
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Course with ID {id} was not found."
            );
        }

        var authResult = await authorizationService.AuthorizeAsync(User, course, "CanEditCourse");
        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        course.Title = dto.Title;
        await context.SaveChangesAsync(ct);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Instructor,Admin")]
    [EndpointSummary("Delete a course")]
    [EndpointDescription("Permanently deletes a specific course. Requires ownership or Admin privileges.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCourse(int id, CancellationToken ct = default)
    {
        var course = await context.Courses.FindAsync([id], ct);

        if (course is null)
        {
            return Problem(
                title: "Course Not Found",
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Course with ID {id} was not found."
            );
        }

        var authResult = await authorizationService.AuthorizeAsync(User, course, "CanEditCourse");
        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        context.Courses.Remove(course);
        await context.SaveChangesAsync(ct);

        return NoContent();
    }
}

public record CreateCourseRequestDto(string Code, string Title, int MaxCapacity);
public record UpdateCourseDto(string Title);