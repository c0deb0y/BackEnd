namespace StudentServices.Api.Models;

public sealed class Student
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
