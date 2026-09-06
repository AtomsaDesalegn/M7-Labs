using MediatR;
using Microsoft.EntityFrameworkCore;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;

namespace TmsApi.Application.Enrollments.Queries;

public class GetStudentScheduleQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetStudentScheduleQuery, ScheduleDto>
{
    public async Task<ScheduleDto> Handle(
        GetStudentScheduleQuery request,
        CancellationToken cancellationToken)
    {
        var enrollments = await context.Enrollments
            .AsNoTracking()
            .Where((Enrollment e) => e.StudentId == request.StudentId)
            .Include(e => e.Course)
            .ToListAsync(cancellationToken);

        var courses = enrollments.Select(e => new ScheduleItemDto(
            e.Course?.Code ?? string.Empty,
            e.Course?.Title ?? string.Empty,
            e.Course?.Schedule ?? string.Empty,
            e.Status.ToString()
        )).ToList();

        return new ScheduleDto(request.StudentId, courses);
    }
}