using Microsoft.EntityFrameworkCore;
using TmsApi.Domain.Entities;

namespace TmsApi.Infrastructure.Persistence;

public static class DataSeeder
{
    private static readonly (string Code, string Title, int MaxCapacity)[] Courses =
    [
        ("CSE-101", "Web Development Fundamentals", 30),
        ("CSE-102", "TypeScript Essentials", 30),
        ("CSE-103", "Git and Collaborative Workflows", 25),
        ("CSE-201", "ASP.NET Core Fundamentals", 28),
        ("CSE-202", "Entity Framework Core and PostgreSQL", 28),
        ("CSE-203", "Building RESTful Web APIs", 28),
        ("CSE-301", "Advanced Web API Patterns", 24),
        ("CSE-302", "Angular Fundamentals", 26),
        ("CSE-303", "Angular Advanced", 24),
        ("CSE-304", "Full-Stack Integration", 22),
        ("CSE-305", "Testing and Quality Assurance", 22),
        ("CSE-306", "Security and Authentication", 20),
        ("DAT-101", "Database Design Foundations", 30),
        ("DAT-201", "Advanced SQL and Indexing", 26),
        ("DAT-202", "Data Modelling for the Web", 26),
        ("ARC-101", "Software Architecture Patterns", 22),
        ("ARC-201", "Cloud-Native Architecture", 22),
        ("DEV-101", "DevOps Foundations", 24),
        ("DEV-201", "Continuous Delivery Pipelines", 22),
        ("MOB-101", "Mobile App Foundations", 24),
        ("MOB-201", "Cross-Platform Mobile", 22),
        ("AI-101", "Applied Machine Learning", 20),
        ("AI-201", "Generative AI for Developers", 18),
        ("UX-101", "UX Research and Wireframing", 24),
        ("UX-201", "Design Systems and Tokens", 22),
    ];

    private static readonly (string RegNum, string Name, int Age, decimal Gpa)[] StudentsData =
    [
        ("STU-001", "Leul Gebre", 22, 3.8m),
        ("STU-002", "Abebe Bikila", 24, 3.5m),
        ("STU-003", "Marta Tadesse", 21, 3.9m),
        ("STU-004", "Yonas Alemu", 23, 3.2m),
        ("STU-005", "Selamawit Kebede", 22, 3.7m),
        ("STU-006", "Dawit Haile", 25, 3.1m),
        ("STU-007", "Bethlehem Worku", 20, 3.6m),
        ("STU-008", "Kaleb Girma", 23, 3.4m),
        ("STU-009", "Tigist Assefa", 21, 3.8m),
        ("STU-010", "Ermias Tesfaye", 24, 3.3m)
    ];

    public static async Task SeedAsync(TmsDbContext context, CancellationToken ct = default)
    {
        Console.WriteLine("========> SEEDER IS RUNNING <==========");

        try
        {
            await context.Database.EnsureCreatedAsync(ct);
            Console.WriteLine("========> DATABASE CREATED / INITIALIZED <==========");

            // 1. Seed Courses
            if (!await context.Courses.AnyAsync(ct))
            {
                Console.WriteLine("========> SEEDER: SEEDING COURSES <==========");
                foreach (var (code, title, maxCapacity) in Courses)
                {
                    context.Courses.Add(new Course
                    {
                        Code = code,
                        Title = title,
                        MaxCapacity = maxCapacity
                    });
                }
                await context.SaveChangesAsync(ct);
            }

            // 2. Seed Students
            if (!await context.Students.AnyAsync(ct))
            {
                Console.WriteLine("========> SEEDER: SEEDING STUDENTS <==========");

                // Ensure there is a default fallback system user or generate placeholder IDs for seeded students
                string defaultUserId = "system-seed-user-id";

                foreach (var (regNum, name, age, gpa) in StudentsData)
                {
                    context.Students.Add(new Student
                    {
                        UserId = defaultUserId, // Satisfies the required UserId property
                        RegistrationNumber = regNum,
                        Name = name,
                        Age = age,
                        GPA = gpa,
                        IsActive = true,
                        IsDeleted = false
                    });
                }
                await context.SaveChangesAsync(ct);
            }

            // 3. Seed Enrollments
            if (!await context.Enrollments.AnyAsync(ct))
            {
                Console.WriteLine("========> SEEDER: SEEDING ENROLLMENTS <==========");

                var allStudents = await context.Students.ToListAsync(ct);
                var allCourses = await context.Courses.ToListAsync(ct);

                if (allStudents.Count != 0 && allCourses.Count != 0)
                {
                    var enrollments = new List<Enrollment>();
                    var random = new Random(42);

                    foreach (var student in allStudents)
                    {
                        int courseCount = random.Next(2, 5);
                        var selectedCourses = allCourses.OrderBy(_ => random.Next()).Take(courseCount);

                        foreach (var course in selectedCourses)
                        {
                            enrollments.Add(new Enrollment
                            {
                                StudentId = student.Id,
                                CourseId = course.Id,
                                EnrolledAt = DateTime.UtcNow.AddDays(-random.Next(1, 60)),
                                IsArchived = false
                            });
                        }
                    }

                    context.Enrollments.AddRange(enrollments);
                    await context.SaveChangesAsync(ct);
                }
            }

            Console.WriteLine("========> SEEDING COMPLETE <==========");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"========> SEEDER ERROR: {ex.Message} <==========");
            Console.WriteLine(ex.StackTrace);
            throw;
        }
    }
}