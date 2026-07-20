namespace TmsApi.Application.DTOs;

public record EnrollmentResponseDto
{
    public int Id { get; init; }
    public int CourseId { get; init; }
    public int StudentId { get; init; }
    public DateTime EnrolledAt { get; init; }

    // Required for the Select projection to continue working:
    public EnrollmentResponseDto(int id, int courseId, int studentId, DateTime enrolledAt)
    {
        Id = id;
        CourseId = courseId;
        StudentId = studentId;
        EnrolledAt = enrolledAt;
    }
}