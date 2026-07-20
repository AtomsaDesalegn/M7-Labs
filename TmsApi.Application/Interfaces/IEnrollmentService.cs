using TmsApi.Application.DTOs;
using LanguageExt;
using TmsApi.Application.Common;

namespace TmsApi.Application.Interfaces;

public interface IEnrollmentService
{
    Task<EnrollmentResponseDto?> GetByIdAsync(int courseId, int id, CancellationToken ct);
    Task<EnrollmentResponseDto> CreateAsync(int courseId, EnrollStudentRequest request, CancellationToken ct);
    Task<IEnumerable<EnrollmentResponseDto>> GetByCourseIdAsync(int courseId, CancellationToken ct);

    Task<IEnumerable<TmsApi.Domain.Entities.Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken ct);
    
  
    Task<bool> ExistsAsync(int courseId, int studentId, CancellationToken ct);

    Task<bool> ExistsAsync(int studentId, string courseCode, CancellationToken ct);

    Task<Either<IError, IReadOnlyList<EnrollmentResponseDto>>> GetEnrollmentsForCourseAsync(int courseId, CancellationToken ct);
}