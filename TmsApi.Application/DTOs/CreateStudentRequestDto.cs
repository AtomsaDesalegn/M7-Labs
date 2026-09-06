namespace TmsApi.Application.DTOs;

public record CreateStudentRequestDto(
    string UserId,
    string RegistrationNumber,
    string Name,
    decimal GPA,
    int Age
);