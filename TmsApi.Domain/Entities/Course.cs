namespace TmsApi.Domain.Entities;

public class Course
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Title { get; set; }
    public int MaxCapacity { get; set; }

    // Foreign key string storing the instructor's User Id
    public string? InstructorId { get; set; }

    // Navigation property for many-to-many relationship
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}