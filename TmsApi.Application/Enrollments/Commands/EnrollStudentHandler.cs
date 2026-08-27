using MediatR;
using TmsApi.Application.Common;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;

namespace TmsApi.Application.Enrollments.Commands;

public class EnrollStudentHandler(
    IEnrollmentService enrollmentService,
    ICourseService courseService)
    : IRequestHandler<EnrollStudentCommand, Result<EnrollmentCreated, EnrollmentError>>
{
    public async Task<Result<EnrollmentCreated, EnrollmentError>> Handle(
        EnrollStudentCommand command, CancellationToken ct)
    {
        var course = await courseService.GetByCodeAsync(command.CourseCode, ct);

        if (course is null)
            return Result<EnrollmentCreated, EnrollmentError>.Failure(
                EnrollmentError.CourseNotFound(command.CourseCode));

        if ((course.Enrollments?.Count ?? 0) >= course.MaxCapacity)
            return Result<EnrollmentCreated, EnrollmentError>.Failure(
                EnrollmentError.CourseFull(course.Title, course.MaxCapacity));

        if (await enrollmentService.ExistsAsync(command.StudentId, command.CourseCode, ct))
            return Result<EnrollmentCreated, EnrollmentError>.Failure(
                EnrollmentError.AlreadyEnrolled(command.StudentId, command.CourseCode));

        var request = new EnrollStudentRequest { StudentId = command.StudentId };
        var enrollmentDto = await enrollmentService.CreateAsync(course.Id, request, ct);

        // Updated to use 'Id' to match the updated EnrollmentCreated record definition
        return Result<EnrollmentCreated, EnrollmentError>.Success(
            new EnrollmentCreated(enrollmentDto.Id, enrollmentDto.StudentId, course.Code));
    }
}