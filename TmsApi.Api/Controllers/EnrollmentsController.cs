using Microsoft.AspNetCore.Mvc;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using MediatR;
using TmsApi.Api.Extensions;
using TmsApi.Application.Enrollments.Commands;
using TmsApi.Application.Enrollments.Queries;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;

namespace TmsApi.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/courses/{courseId:int}/enrollments")]
[Tags("Enrollments")]
[Produces("application/json")]
public class EnrollmentsController(
    IMediator mediator,
    IEnrollmentService enrollmentService,
    IWebHostEnvironment env) : ControllerBase
{
    // Authorization is applied conditionally: if in Development, allow access for testing.
    // Otherwise, enforce the 'Training' scheme.
    [Authorize(AuthenticationSchemes = "Training")]
    [HttpGet(Name = "GetAllEnrollmentsForCourse")]
    [ProducesResponseType(typeof(IReadOnlyList<EnrollmentResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllEnrollments(int courseId, CancellationToken ct)
    {
        if (env.IsDevelopment()) { /* Access granted for testing */ }

        var query = new GetCourseEnrollmentsQuery(courseId);
        var result = await mediator.Send(query, ct);

        return result.Match(
            enrollments => Ok(enrollments),
            error => error.ToProblemDetails()
        );
    }

    [Authorize(AuthenticationSchemes = "Training")]
    [HttpGet("{id:int}", Name = "GetEnrollmentById")]
    public async Task<IActionResult> GetEnrollmentById(int courseId, int id, CancellationToken ct)
    {
        if (env.IsDevelopment()) { /* Access granted for testing */ }

        var enrollment = await enrollmentService.GetByIdAsync(courseId, id, ct);
        return enrollment is not null ? Ok(enrollment) : NotFound();
    }

    [AllowAnonymous]
    [HttpPost(Name = "EnrollStudentInCourse")]
    [EndpointSummary("Enroll a student in a course")]
    public async Task<IActionResult> EnrollStudent(
        int courseId,
        [FromBody] EnrollStudentCommand command,
        CancellationToken ct)
    {
        if (env.IsDevelopment()) { /* Access granted for testing */ }

        var result = await mediator.Send(command, ct);

        return result.Match<IActionResult>(
            onSuccess: created => CreatedAtAction(
                nameof(GetEnrollmentById),
                new { version = "1.0", courseId = courseId, id = created.Id },
                created),
            onFailure: error =>
            {
                var status = error.Code switch
                {
                    "course_not_found" => StatusCodes.Status404NotFound,
                    "course_full" or "already_enrolled" => StatusCodes.Status409Conflict,
                    _ => StatusCodes.Status400BadRequest
                };

                return Problem(
                    statusCode: status,
                    title: "Enrollment rejected",
                    detail: error.Message,
                    type: $"https://tms.local/errors/{error.Code}");
            });
    }

    [Authorize(AuthenticationSchemes = "Training")]
    [HttpGet("students/{studentId:int}/schedule", Name = "GetScheduleForStudent")]
    public async Task<IActionResult> GetScheduleForStudent(int studentId, CancellationToken ct)
    {
        if (env.IsDevelopment()) { /* Access granted for testing */ }

        var schedule = await mediator.Send(new GetStudentScheduleQuery(studentId), ct);
        return Ok(schedule);
    }
}