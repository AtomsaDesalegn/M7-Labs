using MediatR;
using TmsApi.Application.DTOs;

namespace TmsApi.Application.Students.Queries;

public record GetStudentsForInstructorQuery() : IRequest<IEnumerable<StudentResponseDto>>;