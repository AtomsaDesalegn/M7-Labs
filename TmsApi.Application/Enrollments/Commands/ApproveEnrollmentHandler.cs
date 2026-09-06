using MediatR;
using TmsApi.Application.Common;
using TmsApi.Application.Interfaces; // your service interfaces namespace

namespace TmsApi.Application.Enrollments.Commands;

public class ApproveEnrollmentHandler(
    IEnrollmentService enrollmentService
    ) : IRequestHandler<ApproveEnrollmentCommand, Result<SuccessResponse, EnrollmentError>>
{
    public async Task<Result<SuccessResponse, EnrollmentError>> Handle(
        ApproveEnrollmentCommand request,
        CancellationToken ct)
    {
        // Call the service to handle the approval logic
        var success = await enrollmentService.ApproveAsync(request.EnrollmentId, ct);

        if (!success)
            return Result<SuccessResponse, EnrollmentError>.Failure(
                EnrollmentError.NotFound(request.EnrollmentId));

        return Result<SuccessResponse, EnrollmentError>.Success(new SuccessResponse());
    }
}

public record SuccessResponse();