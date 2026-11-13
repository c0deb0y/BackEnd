namespace StudentServices.Api.Contracts.Responses;

public sealed class StudentResponse
{
    public Guid Id { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public CourseResponse[] Courses { get; init; } = [];
}
