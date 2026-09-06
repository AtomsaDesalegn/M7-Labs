using MediatR;
using TmsApi.Application.Common;

namespace TmsApi.Application.Enrollments.Commands;

public record RejectEnrollmentCommand(int EnrollmentId)
    : IRequest<Result<SuccessResponse, EnrollmentError>>;