namespace TmsApi.Application.DTOs;

public record EnrollmentResponseDto(
    int Id,
    int CourseId,
    string CourseTitle,
    int StudentId,
    string StudentName,
    DateTime EnrolledAt,
    decimal? Grade = null,
    string Status = "Pending"
);