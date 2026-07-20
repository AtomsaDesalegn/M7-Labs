using TmsApi.Application.DTOs;
using TmsApi.Domain.Entities;

namespace TmsApi.Application.Interfaces;

public interface ICourseService
{
Task<CourseResponseDto?> GetByIdAsync(int id, CancellationToken ct);
Task<CourseResponseDto> CreateAsync(CreateCourseRequest course, CancellationToken ct);
Task<IEnumerable<Course>> GetAllAsync(CancellationToken ct);
Task<bool> DeleteAsync(int id, CancellationToken ct);
Task<bool> CodeExistsAsync(string code, CancellationToken ct);

Task<TmsApi.Domain.Entities.Course?> GetByCodeAsync(string code, CancellationToken ct);
}