using TmsApi.Application.DTOs;

namespace TmsApi.Application.Interfaces;

public interface ICachedCourseService
{
    Task<CourseResponseDto?> GetCourseAsync(string code, CancellationToken ct);
    Task<List<CourseResponseDto>> GetAllCoursesAsync(CancellationToken ct);
    Task InvalidateCourseCacheAsync(CancellationToken ct);

    // Pass-through methods for write/existence checks used by CourseController
    Task<bool> CodeExistsAsync(string code, CancellationToken ct);
    Task<CourseResponseDto> CreateAsync(CreateCourseRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}