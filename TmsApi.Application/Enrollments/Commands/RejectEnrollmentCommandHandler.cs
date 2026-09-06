using MediatR;
using TmsApi.Application.Common;
using TmsApi.Application.Interfaces;

namespace TmsApi.Application.Enrollments.Commands;

public class RejectEnrollmentCommandHandler(
    IEnrollmentService enrollmentService
    ) : IRequestHandler<RejectEnrollmentCommand, Result<SuccessResponse, EnrollmentError>>
{
    public async Task<Result<SuccessResponse, EnrollmentError>> Handle(
        RejectEnrollmentCommand request,
        CancellationToken ct)
    {
        var success = await enrollmentService.RejectAsync(request.EnrollmentId, ct);

        if (!success)
            return Result<SuccessResponse, EnrollmentError>.Failure(
                EnrollmentError.NotFound(request.EnrollmentId));

        return Result<SuccessResponse, EnrollmentError>.Success(new SuccessResponse());
    }
}