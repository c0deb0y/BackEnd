using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StudentServices.Api.Models;

namespace StudentServices.Api.IntegrationTests;

public abstract class IntegrationTestBase
{
    private ApiFactory? _factory;
    private TestDatabase? _database;
    protected HttpClient Client { get; private set; } = null!;
    private protected TestDatabase Database => _database!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new ApiFactory();
        _database = _factory.Services.GetRequiredService<TestDatabase>();
        await _database.BeginAsync();
        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        try
        {
            if (_database is not null) await _database.RollbackAndVerifyAsync();
        }
        finally
        {
            Client?.Dispose();
            if (_factory is not null) await _factory.DisposeAsync();
        }
    }

    protected async Task<Course> SeedCourseAsync(string name = "Algorithms")
    {
        await using var db = Database.CreateContext();
        var course = new Course { Name = $"{Database.DataPrefix}-{name}" };
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return course;
    }

    protected async Task<Student> SeedStudentAsync(params Course[] courses)
    {
        await using var db = Database.CreateContext();
        var student = new Student
        {
            FirstName = Database.DataPrefix,
            LastName = "Student",
            Department = "Computing",
            DateOfBirth = new DateOnly(2000, 12, 10)
        };
        foreach (var course in courses)
        {
            db.Courses.Attach(course);
            student.Courses.Add(course);
        }
        db.Students.Add(student);
        await db.SaveChangesAsync();
        return student;
    }

    protected CreateStudentRequest CreateRequest(params Guid[] courseIds) => new()
    {
        FirstName = $" {Database.DataPrefix} ",
        LastName = " Lovelace ",
        Department = " Computing ",
        DateOfBirth = new DateOnly(2000, 12, 10),
        CourseIds = courseIds
    };
}
