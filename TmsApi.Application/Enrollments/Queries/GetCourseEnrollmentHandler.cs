using MediatR;
using LanguageExt;
using TmsApi.Application.Common;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;

namespace TmsApi.Application.Enrollments.Queries;

public class GetCourseEnrollmentsQueryHandler :
    IRequestHandler<GetCourseEnrollmentsQuery, Either<IError, IReadOnlyList<EnrollmentResponseDto>>>
{
    private readonly IEnrollmentService _enrollmentService;

    public GetCourseEnrollmentsQueryHandler(IEnrollmentService enrollmentService)
    {
        _enrollmentService = enrollmentService;
    }

    public async Task<Either<IError, IReadOnlyList<EnrollmentResponseDto>>> Handle(
        GetCourseEnrollmentsQuery request,
        CancellationToken cancellationToken)
    {
        // Simply call the service and return the result
        return await _enrollmentService.GetEnrollmentsForCourseAsync(request.CourseId, cancellationToken);
    }
}