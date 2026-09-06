using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TmsApi.Api.Hubs;
using TmsApi.Application.Enrollments.Commands;
using TmsApi.Application.Enrollments.Queries;
using TmsApi.Application.Interfaces;
using TmsApi.Application.Students.Queries;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Identity;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Api.Controllers.V2;

[ApiController]
[Route("api/v{version:apiVersion}/admin/enrollments")]
[ApiVersion("2.0")]
public class EnrollmentsController(
    IMediator mediator,
    IHubContext<TmsHub> hubContext,
    TmsDbContext context,
    UserManager<TmsUser> userManager,
    IEnrollmentService enrollmentService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var enrollments = await enrollmentService.GetAllAsync(ct);
        return Ok(enrollments);
    }

    [HttpPost]
    public async Task<IActionResult> Enroll(
        [FromBody] EnrollCourseRequestDto model, CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized("User is not authenticated.");

        string fullName = $"{user.FirstName} {user.LastName}";

        var student = await context.Students
            .FirstOrDefaultAsync(s => s.Name == fullName, ct);

        if (student == null)
        {
            student = new Student
            {
                UserId = user.Id,
                Name = fullName,
                RegistrationNumber = $"REG-{Guid.NewGuid().ToString().Substring(0, 6).ToUpper()}",
                GPA = 3.5m,
                Age = 27
            };
            context.Students.Add(student);
            await context.SaveChangesAsync(ct);
        }

        var command = new EnrollStudentCommand(student.Id, model.CourseCode);

        var result = await mediator.Send(command, ct);

        return result.Match<IActionResult>(
            onSuccess: created =>
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await hubContext.Clients.All.SendAsync("EnrollmentCreated", created);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"SIGNALR BROADCAST ERROR: {ex.Message}");
                    }
                });

                return CreatedAtAction(
                    nameof(GetSchedule),
                    new { studentId = created.StudentId },
                    created);
            },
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

    [HttpGet("{studentId}/schedule")]
    public async Task<IActionResult> GetSchedule(
        int studentId, CancellationToken ct)
    {
        var schedule = await mediator.Send(
            new GetStudentScheduleQuery(studentId), ct);

        return Ok(schedule);
    }

    [HttpPost("{id}/approve")]
    public async Task<IActionResult> Approve(string id, CancellationToken ct)
    {
        if (!int.TryParse(id, out var enrollmentId))
        {
            return BadRequest("Invalid enrollment ID format.");
        }

        var result = await mediator.Send(new ApproveEnrollmentCommand(enrollmentId), ct);

        return result.Match<IActionResult>(
            onSuccess: response =>
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await hubContext.Clients.All.SendAsync("EnrollmentStatusUpdated", new { id = enrollmentId, status = "Approved" });
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"SIGNALR BROADCAST ERROR: {ex.Message}");
                    }
                });

                return NoContent();
            },
            onFailure: error => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Approval failed",
                detail: error.Message));
    }

    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(string id, CancellationToken ct)
    {
        if (!int.TryParse(id, out var enrollmentId))
        {
            return BadRequest("Invalid enrollment ID format.");
        }

        var result = await mediator.Send(new RejectEnrollmentCommand(enrollmentId), ct);

        return result.Match<IActionResult>(
            onSuccess: response =>
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await hubContext.Clients.All.SendAsync("EnrollmentStatusUpdated", new { id = enrollmentId, status = "Rejected" });
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"SIGNALR BROADCAST ERROR: {ex.Message}");
                    }
                });

                return NoContent();
            },
            onFailure: error => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Rejection failed",
                detail: error.Message));
    }


    [HttpGet("students")]
    public async Task<IActionResult> GetStudentsForInstructor(CancellationToken ct)
    {
        var students = await mediator.Send(new GetStudentsForInstructorQuery(), ct);
        return Ok(students);
    }
}

public class EnrollCourseRequestDto
{
    public string CourseCode { get; set; } = string.Empty;
}