using MediatR;
using TmsApi.Application.DTOs; 
using LanguageExt;
using TmsApi.Application.Common;

namespace TmsApi.Application.Enrollments.Queries;

public record GetCourseEnrollmentsQuery(int CourseId, int PageNumber = 1, int PageSize = 10) : IRequest<Either<IError, IReadOnlyList<EnrollmentResponseDto>>>;