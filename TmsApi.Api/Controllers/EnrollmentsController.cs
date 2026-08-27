// File: TmsApi.Api/Controllers/EnrollmentsController.cs
using Microsoft.AspNetCore.Mvc;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using MediatR;
using TmsApi.Api.Extensions;
using TmsApi.Application.Enrollments.Commands;
using TmsApi.Application.Enrollments.Queries;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TmsApi.Api.Hubs;
using TmsApi.Domain.Entities;
using TmsApi.Application.Hubs;

namespace TmsApi.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/courses/{courseId:int}/enrollments")]
[Tags("Enrollments")]
[Produces("application/json")]
public class EnrollmentsController(
    IMediator mediator,
    IEnrollmentService enrollmentService,
    IHubContext<TmsHub, ITmsHubClient> hubContext,
    IWebHostEnvironment env) : ControllerBase
{
    [Authorize(AuthenticationSchemes = "Training")]
    [HttpGet(Name = "GetAllEnrollmentsForCourse")]
    [EndpointSummary("List enrollments for a course")]
    [EndpointDescription("Retrieves all student enrollments for a specific course with pagination support.")]
    [ProducesResponseType(typeof(IReadOnlyList<EnrollmentResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllEnrollments(
        int courseId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        if (env.IsDevelopment()) { /* Access granted for testing */ }

        var query = new GetCourseEnrollmentsQuery(courseId, pageNumber, pageSize);
        var result = await mediator.Send(query, ct);

        return result.Match(
            enrollments => Ok(enrollments),
            error => error.ToProblemDetails()
        );
    }

    [Authorize(AuthenticationSchemes = "Training")]
    [HttpGet("{id:int}", Name = "GetEnrollmentById")]
    [EndpointSummary("Get an enrollment by ID")]
    [EndpointDescription("Retrieves details of a specific student enrollment inside a course.")]
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEnrollmentById(int courseId, int id, CancellationToken ct)
    {
        if (env.IsDevelopment()) { /* Access granted for testing */ }

        var enrollment = await enrollmentService.GetByIdAsync(courseId, id, ct);
        return enrollment is not null ? Ok(enrollment) : NotFound();
    }

    [AllowAnonymous]
    [HttpPost(Name = "EnrollStudentInCourse")]
    [EndpointSummary("Enroll a student in a course")]
    [EndpointDescription("Registers a student into a specified course if capacity allows.")]
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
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

    [HttpPatch("{id:int}/status", Name = "UpdateEnrollmentStatus")]
    [EndpointSummary("Update enrollment status")]
    [EndpointDescription("Approves or rejects a student enrollment status and pushes a live SignalR notification.")]
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateEnrollmentStatus(
        int courseId,
        int id,
        [FromBody] EnrollmentStatus newStatus,
        CancellationToken ct)
    {
        var updatedEnrollment = await enrollmentService.UpdateStatusAsync(id, newStatus, ct);

        if (updatedEnrollment is null)
        {
            return NotFound(new { message = $"Enrollment with ID {id} not found." });
        }

        // Broadcast to SignalR clients after DB update succeeds
        await hubContext.Clients.All.ReceiveEnrollmentStatusApproved(id, newStatus.ToString());

        return Ok(updatedEnrollment);
    }

    [HttpDelete("{id:int}", Name = "DeleteEnrollment")]
    [EndpointSummary("Delete an enrollment record")]
    [EndpointDescription("Permanently removes or deletes an enrollment record from the course.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEnrollment(int courseId, int id, CancellationToken ct)
    {
        var isDeleted = await enrollmentService.DeleteAsync(id, ct);

        if (!isDeleted)
        {
            return NotFound(new { message = $"Enrollment with ID {id} not found." });
        }

        return NoContent();
    }

    [Authorize(AuthenticationSchemes = "Training")]
    [HttpGet("students/{studentId:int}/schedule", Name = "GetScheduleForStudent")]
    [EndpointSummary("Get student schedule")]
    [EndpointDescription("Retrieves the full course schedule and enrolled items for a specific student.")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScheduleForStudent(int studentId, CancellationToken ct)
    {
        if (env.IsDevelopment()) { /* Access granted for testing */ }

        var schedule = await mediator.Send(new GetStudentScheduleQuery(studentId), ct);
        return Ok(schedule);
    }
}