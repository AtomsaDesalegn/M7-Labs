using MediatR;
using Microsoft.EntityFrameworkCore;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;

namespace TmsApi.Application.Students.Queries;

public class GetStudentsForInstructorQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetStudentsForInstructorQuery, IEnumerable<StudentResponseDto>>
{
    public async Task<IEnumerable<StudentResponseDto>> Handle(
        GetStudentsForInstructorQuery request,
        CancellationToken cancellationToken)
    {
        return await context.Students
            .AsNoTracking()
            .Select(s => new StudentResponseDto(
                s.Id,
                s.RegistrationNumber,
                s.Name,
                s.GPA,
                s.Age,
                s.IsActive
            ))
            .ToListAsync(cancellationToken);
    }
}