namespace StudentServices.Api.Contracts.Responses;

public sealed class CourseResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
}
