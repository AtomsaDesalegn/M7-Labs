namespace TmsApi.Domain.Entities;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


// 1. C# 'EnrollmentStatus'
public enum EnrollmentStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public class Enrollment
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }

    // 🟢 Added Status for Exercise 5 Approval Flow
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Pending;

    public decimal? Grade { get; set; } // Nullable, as student may be currently enrolled
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;


    // Navigation properties
    public Student? Student { get; set; }
    public Course? Course { get; set; }
    public bool IsArchived { get; set; } = false;
}