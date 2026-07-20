using MediatR;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;

namespace TmsApi.Application.Enrollments.Queries;

public class GetStudentScheduleHandler(IEnrollmentService repo)
    : IRequestHandler<GetStudentScheduleQuery, ScheduleDto>
{
    public async Task<ScheduleDto> Handle(
        GetStudentScheduleQuery query, CancellationToken ct)
    {
        var enrollments = await repo.GetByStudentIdAsync(query.StudentId, ct);

        // Using null-conditional operator (?.) to prevent NullReferenceException
        var items = enrollments.Select(e => new ScheduleItemDto(
            e.Course?.Code ?? "Unknown",
            e.Course?.Title ?? "Unknown",
            "TBD")).ToList();

        return new ScheduleDto(query.StudentId, items);
    }
}