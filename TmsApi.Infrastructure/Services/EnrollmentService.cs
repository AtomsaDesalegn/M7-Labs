using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;
using LanguageExt;
using TmsApi.Application.Common;

namespace TmsApi.Infrastructure.Services;

public class EnrollmentService(TmsDbContext context, ILogger<EnrollmentService> logger) : IEnrollmentService
{
    public Task<EnrollmentResponseDto?> GetByIdAsync(int courseId, int id, CancellationToken ct) =>
        context.Enrollments
            .AsNoTracking()
            .Where(e => e.Id == id && e.CourseId == courseId)
            .Select(e => new EnrollmentResponseDto(e.Id, e.CourseId, e.StudentId, e.EnrolledAt))
            .FirstOrDefaultAsync(ct);

    public async Task<EnrollmentResponseDto> CreateAsync(int courseId, EnrollStudentRequest request, CancellationToken ct)
    {
        var enrollment = new Enrollment
        {
            CourseId = courseId,
            StudentId = request.StudentId,
            EnrolledAt = DateTime.UtcNow
        };

        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Successfully created enrollment for student {StudentId} in course {CourseId}.", request.StudentId, courseId);

        var result = await GetByIdAsync(courseId, enrollment.Id, ct);

        return result ?? throw new InvalidOperationException("Failed to retrieve the newly created enrollment.");
    }

    public async Task<Either<IError, IReadOnlyList<EnrollmentResponseDto>>> GetEnrollmentsForCourseAsync(int courseId, CancellationToken ct)
    {
        var enrollments = await context.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .Select(e => new EnrollmentResponseDto(e.Id, e.CourseId, e.StudentId, e.EnrolledAt))
            .ToListAsync(ct);

        // Corrected: Wrapped in Prelude.Right to satisfy the Either<IError, ...> return type
        return Prelude.Right<IError, IReadOnlyList<EnrollmentResponseDto>>(enrollments);
    }

    public async Task<IEnumerable<EnrollmentResponseDto>> GetByCourseIdAsync(int courseId, CancellationToken ct) =>
        await context.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .Select(e => new EnrollmentResponseDto(
                e.Id,
                e.CourseId,
                e.StudentId,
                e.EnrolledAt,
                e.Grade,
                e.Status.ToString()
            ))
            .ToListAsync(ct);

    public async Task<IEnumerable<TmsApi.Domain.Entities.Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken ct)
    {
        return await context.Enrollments
            .Include(e => e.Course)
            .Where(e => e.StudentId == studentId)
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsAsync(int courseId, int studentId, CancellationToken ct)
    {
        return await context.Enrollments
            .AnyAsync(e => e.CourseId == courseId && e.StudentId == studentId, ct);
    }

    public async Task<bool> ExistsAsync(int studentId, string courseCode, CancellationToken ct)
    {
        return await context.Enrollments
            .AnyAsync(e => e.StudentId == studentId && e.Course.Code == courseCode, ct);
    }

    public async Task AddAsync(TmsApi.Domain.Entities.Enrollment enrollment, CancellationToken ct)
    {
        await context.Enrollments.AddAsync(enrollment, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task<EnrollmentResponseDto?> UpdateStatusAsync(int id, EnrollmentStatus newStatus, CancellationToken ct)
    {

        var enrollment = await context.Enrollments.FindAsync(new object[] { id }, ct);

        if (enrollment is null)
        {
            return null;
        }

    
        enrollment.Status = newStatus;


        await context.SaveChangesAsync(ct);


        return new EnrollmentResponseDto(
           enrollment.Id,
           enrollment.CourseId,
           enrollment.StudentId,
           enrollment.EnrolledAt,
           enrollment.Grade,
           enrollment.Status.ToString()
       );
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var enrollment = await context.Enrollments.FindAsync(new object[] { id }, ct);

        if (enrollment is null)
        {
            return false;
        }

        context.Enrollments.Remove(enrollment);
        await context.SaveChangesAsync(ct);

        return true;
    }
}