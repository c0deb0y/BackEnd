namespace StudentServices.Api.Models;

public sealed class Course
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
