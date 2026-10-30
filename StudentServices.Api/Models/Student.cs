namespace StudentServices.Api.Models;

public sealed record Student(
    Guid Id,
    string FirstName,
    string LastName,
    string Department,
    DateOnly DateOfBirth);
