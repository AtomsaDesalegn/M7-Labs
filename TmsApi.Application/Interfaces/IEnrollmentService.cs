using TmsApi.Application.DTOs;
using LanguageExt;
using TmsApi.Application.Common;
using TmsApi.Domain.Entities;

namespace TmsApi.Application.Interfaces;

public interface IEnrollmentService
{
    Task<EnrollmentResponseDto?> GetByIdAsync(int courseId, int id, CancellationToken ct);
    Task<EnrollmentResponseDto> CreateAsync(int courseId, EnrollStudentRequest request, CancellationToken ct);
    Task<IEnumerable<EnrollmentResponseDto>> GetByCourseIdAsync(int courseId, CancellationToken ct);

    Task<IEnumerable<TmsApi.Domain.Entities.Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken ct);

    Task<bool> ExistsAsync(int courseId, int studentId, CancellationToken ct);

    Task<bool> ExistsAsync(int studentId, string courseCode, CancellationToken ct);

    Task<EnrollmentResponseDto?> UpdateStatusAsync(int id, EnrollmentStatus newStatus, CancellationToken ct);

    Task<bool> DeleteAsync(int id, CancellationToken ct);

    Task<Either<IError, IReadOnlyList<EnrollmentResponseDto>>> GetEnrollmentsForCourseAsync(int courseId, CancellationToken ct);

    Task AddAsync(Enrollment enrollment, CancellationToken ct);

    Task<bool> ApproveAsync(int enrollmentId, CancellationToken ct);
    Task<bool> RejectAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<EnrollmentResponseDto>> GetAllAsync(CancellationToken ct = default);
}