using System.ComponentModel.DataAnnotations;

namespace StudentServices.Api.Models;

public sealed class CreateStudentRequest
{
    [Required]
    public string FirstName { get; init; } = string.Empty;

    [Required]
    public string LastName { get; init; } = string.Empty;

    [Required]
    public string Department { get; init; } = string.Empty;

    [Required]
    public DateOnly? DateOfBirth { get; init; }

    [Required]
    public Guid[] CourseIds { get; init; } = [];
}
