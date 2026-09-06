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
    public async Task<EnrollmentResponseDto?> GetByIdAsync(int courseId, int id, CancellationToken ct)
    {
        var enrollment = await context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && e.CourseId == courseId, ct);

        if (enrollment is null) return null;

        return new EnrollmentResponseDto(
            enrollment.Id,
            enrollment.CourseId,
            enrollment.Course?.Title ?? string.Empty,
            enrollment.StudentId,
            enrollment.Student?.Name ?? string.Empty,
            enrollment.EnrolledAt,
            enrollment.Grade,
            enrollment.Status.ToString()
        );
    }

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
            .Include(e => e.Course)
            .Include(e => e.Student)
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .ToListAsync(ct);

        var dtos = enrollments.Select(e => new EnrollmentResponseDto(
            e.Id,
            e.CourseId,
            e.Course?.Title ?? string.Empty,
            e.StudentId,
            e.Student?.Name ?? string.Empty,
            e.EnrolledAt,
            e.Grade,
            e.Status.ToString()
        )).ToList();

        return Prelude.Right<IError, IReadOnlyList<EnrollmentResponseDto>>(dtos);
    }

    public async Task<IEnumerable<EnrollmentResponseDto>> GetByCourseIdAsync(int courseId, CancellationToken ct)
    {
        var enrollments = await context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student)
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .ToListAsync(ct);

        return enrollments.Select(e => new EnrollmentResponseDto(
            e.Id,
            e.CourseId,
            e.Course?.Title ?? string.Empty,
            e.StudentId,
            e.Student?.Name ?? string.Empty,
            e.EnrolledAt,
            e.Grade,
            e.Status.ToString()
        ));
    }

    public async Task<IEnumerable<Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken ct)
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

    public async Task AddAsync(Enrollment enrollment, CancellationToken ct)
    {
        await context.Enrollments.AddAsync(enrollment, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task<EnrollmentResponseDto?> UpdateStatusAsync(int id, EnrollmentStatus newStatus, CancellationToken ct)
    {
        var enrollment = await context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (enrollment is null)
        {
            return null;
        }

        enrollment.Status = newStatus;
        await context.SaveChangesAsync(ct);

        return new EnrollmentResponseDto(
           enrollment.Id,
           enrollment.CourseId,
           enrollment.Course?.Title ?? string.Empty,
           enrollment.StudentId,
           enrollment.Student?.Name ?? string.Empty,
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

    public async Task<bool> ApproveAsync(int enrollmentId, CancellationToken ct)
    {
        var enrollment = await context.Enrollments.FindAsync([enrollmentId], ct);

        if (enrollment is null)
            return false;

        enrollment.Status = EnrollmentStatus.Approved;
        await context.SaveChangesAsync(ct);

        return true;
    }
    public async Task<bool> RejectAsync(int id, CancellationToken ct)
    {
        var enrollment = await context.Enrollments.FindAsync([id], ct);
        if (enrollment == null) return false;

        enrollment.Status = EnrollmentStatus.Rejected;
        await context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<EnrollmentResponseDto>> GetAllAsync(CancellationToken ct = default)
    {
        var enrollments = await context.Enrollments
            .Include(e => e.Course)
            .Include(e => e.Student)
            .AsNoTracking()
            .ToListAsync(ct);

        return enrollments.Select(e => new EnrollmentResponseDto(
            e.Id,
            e.CourseId,
            e.Course?.Title ?? string.Empty,
            e.StudentId,
            e.Student?.Name ?? string.Empty,
            e.EnrolledAt,
            e.Grade,
            e.Status.ToString()
        )).ToList();
    }
}