using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Models;
using StudentServices.Api.Services;

namespace StudentServices.Api.IntegrationTests;

public abstract class IntegrationTestBase
{
    private ApiFactory? _factory;
    private TestDatabase? _database;
    protected HttpClient Client { get; private set; } = null!;
    private protected TestDatabase Database => _database!;
    protected JwtOptions JwtSettings => _factory!.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new ApiFactory();
        _database = _factory.Services.GetRequiredService<TestDatabase>();
        await _database.BeginAsync();
        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAsync(Roles.Admin);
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

    protected async Task<LoginResponse> SignInAsync(string role)
    {
        var username = $"{Database.DataPrefix}-{role}";
        const string password = "IntegrationTest!2026";
        using var scope = _factory!.Services.CreateScope();
        await using var db = Database.CreateContext();
        var user = await db.Users.SingleOrDefaultAsync(user => user.Username == username);
        if (user is null)
        {
            user = new User { Username = username, Role = role };
            user.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>().HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }
        // Login must succeed without an existing bearer token, even when switching roles.
        using var loginClient = _factory!.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await loginClient.PostAsJsonAsync("/api/v1/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.IsNotNull(login);
        Assert.IsFalse(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.AreEqual(username, login.Username);
        Assert.AreEqual(role, login.Role);
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return login;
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
