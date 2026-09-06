using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TmsApi.Application.Common;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Infrastructure.Services;

public class StudentService(TmsDbContext context, ILogger<StudentService> logger) : IStudentService
{
    public async Task<Result<StudentResponseDto, IError>> GetByIdAsync(int id, CancellationToken ct)
    {
        var student = await context.Students
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new StudentResponseDto(s.Id, s.RegistrationNumber, s.Name, s.GPA, s.Age, s.IsActive))
            .FirstOrDefaultAsync(ct);

        if (student is null)
        {
            return Result<StudentResponseDto, IError>.Failure(
                new Error("Student.NotFound", $"Student with ID '{id}' was not found.")
            );
        }

        return Result<StudentResponseDto, IError>.Success(student);
    }

    public async Task<StudentResponseDto> CreateAsync(CreateStudentRequestDto requestDto, CancellationToken ct)
    {
        var student = new Student
        {
            UserId = requestDto.UserId, // Ensure your CreateStudentRequestDto includes UserId
            RegistrationNumber = requestDto.RegistrationNumber,
            Name = requestDto.Name,
            GPA = requestDto.GPA,
            Age = requestDto.Age,
            IsActive = true
        };

        context.Students.Add(student);
        await context.SaveChangesAsync(ct);

        logger.LogInformation("Created student {StudentId} ({RegistrationNumber})", student.Id, student.RegistrationNumber);

        var createdResult = await GetByIdAsync(student.Id, ct);
        return createdResult.Value;
    }

    public async Task<(IEnumerable<StudentResponseDto> Items, int TotalCount)> GetPagedStudentsAsync(int page, int pageSize, CancellationToken ct)
    {
        var totalCount = await context.Students.CountAsync(ct);
        var items = await context.Students
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new StudentResponseDto(s.Id, s.RegistrationNumber, s.Name, s.GPA, s.Age, s.IsActive))
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<IEnumerable<StudentResponseDto>> GetAllAsync(CancellationToken ct)
    {
        return await context.Students
            .AsNoTracking()
            .Select(s => new StudentResponseDto(
                s.Id,
                s.RegistrationNumber,
                s.Name,
                s.GPA,
                s.Age,
                s.IsActive))
            .ToListAsync(ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var student = await context.Students.FindAsync([id], ct);
        if (student == null)
        {
            return false;
        }
        context.Students.Remove(student);
        await context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RegistrationNumberExistsAsync(string regNum, CancellationToken ct) =>
        await context.Students
            .AsNoTracking()
            .AnyAsync(s => s.RegistrationNumber == regNum, ct);
}