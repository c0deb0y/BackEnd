using System.Net.Http.Json;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Models;

namespace StudentServices.Api.IntegrationTests;

[TestClass]
[TestCategory("Integration")]
public sealed class StudentsIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    public async Task Create_PersistsStudentWithDatabaseUuidAndDistinctCourseSubscriptions()
    {
        var first = await SeedCourseAsync("Algorithms");
        var second = await SeedCourseAsync("Databases");

        var response = await Client.PostAsJsonAsync("/api/v1/students", CreateRequest(first.Id, second.Id, first.Id));

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var student = await response.Content.ReadFromJsonAsync<StudentResponse>();
        Assert.IsNotNull(student);
        Assert.AreNotEqual(Guid.Empty, student.Id);
        Assert.AreEqual(Database.DataPrefix, student.FirstName);
        Assert.AreEqual("Lovelace", student.LastName);
        Assert.AreEqual("Computing", student.Department);
        Assert.AreEqual(new DateOnly(2000, 12, 10), student.DateOfBirth);
        CollectionAssert.AreEquivalent(new[] { first.Id, second.Id }, student.Courses.Select(course => course.Id).ToArray());
        Assert.IsNotNull(response.Headers.Location);
        Assert.AreEqual($"/api/v1/students/{student.Id}", response.Headers.Location.AbsolutePath);

        // Verify independently of the response and EF's request change tracker.
        await using var db = Database.CreateContext();
        var saved = await db.Students.AsNoTracking().Include(value => value.Courses).SingleAsync(value => value.Id == student.Id);
        Assert.AreEqual(student.FirstName, saved.FirstName);
        Assert.HasCount(2, saved.Courses);
        var fetched = await Client.GetFromJsonAsync<StudentResponse>(response.Headers.Location);
        Assert.IsNotNull(fetched);
        Assert.AreEqual(student.Id, fetched.Id);
        Assert.HasCount(2, fetched.Courses);
    }

    [TestMethod]
    public async Task Create_WithoutCourses_PersistsStudentWithEmptyCourses()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/students", CreateRequest());

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var student = await response.Content.ReadFromJsonAsync<StudentResponse>();
        Assert.IsNotNull(student);
        Assert.IsEmpty(student.Courses);
        await using var db = Database.CreateContext();
        Assert.IsTrue(await db.Students.AnyAsync(value => value.Id == student.Id));
    }

    [TestMethod]
    public async Task Create_WithUnknownCourse_ReturnsBadRequestWithoutSavingStudent()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/students", CreateRequest(Guid.NewGuid()));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.IsNotNull(problem);
        Assert.AreEqual("One or more course IDs do not exist.", problem.Title);
        await using var db = Database.CreateContext();
        Assert.IsFalse(await db.Students.AnyAsync(student => student.FirstName == Database.DataPrefix));
    }

    [TestMethod]
    [DataRow("FirstName")]
    [DataRow("DateOfBirth")]
    [DataRow("CourseIds")]
    public async Task Create_WithMissingRequiredValue_ReturnsValidationProblem(string missingProperty)
    {
        var payload = new Dictionary<string, object?>
        {
            ["FirstName"] = Database.DataPrefix,
            ["LastName"] = "Student",
            ["Department"] = "Computing",
            ["DateOfBirth"] = "2000-12-10",
            ["CourseIds"] = Array.Empty<Guid>()
        };
        payload[missingProperty] = null;

        var response = await Client.PostAsJsonAsync("/api/v1/students", payload);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.IsNotNull(problem);
        Assert.IsTrue(problem.Errors.Keys.Any(key => key.Equals(missingProperty, StringComparison.OrdinalIgnoreCase)));
        await using var db = Database.CreateContext();
        Assert.IsFalse(await db.Students.AnyAsync(student => student.FirstName == Database.DataPrefix));
    }

    [TestMethod]
    [DataRow(Roles.Admin)]
    [DataRow(Roles.User)]
    public async Task GetAll_IncludesStudentsWithTheirSharedCourses(string role)
    {
        await SignInAsync(role);
        var course = await SeedCourseAsync();
        var first = await SeedStudentAsync(course);
        var second = await SeedStudentAsync(course);

        var students = await Client.GetFromJsonAsync<StudentResponse[]>("/api/v1/students");

        Assert.IsNotNull(students);
        foreach (var expected in new[] { first, second })
        {
            var student = students.Single(student => student.Id == expected.Id);
            Assert.AreEqual(course.Id, student.Courses.Single().Id);
            Assert.AreEqual(course.Name, student.Courses.Single().Name);
        }
    }

    [TestMethod]
    [DataRow(Roles.Admin)]
    [DataRow(Roles.User)]
    public async Task GetById_ReturnsStudentWithCourses(string role)
    {
        await SignInAsync(role);
        var course = await SeedCourseAsync();
        var student = await SeedStudentAsync(course);

        using var response = await Client.GetAsync($"/api/v1/students/{student.Id}");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var returned = await response.Content.ReadFromJsonAsync<StudentResponse>();
        Assert.IsNotNull(returned);
        Assert.AreEqual(student.Id, returned.Id);
        Assert.AreEqual(student.FirstName, returned.FirstName);
        Assert.AreEqual(student.LastName, returned.LastName);
        Assert.AreEqual(student.Department, returned.Department);
        Assert.AreEqual(student.DateOfBirth, returned.DateOfBirth);
        Assert.AreEqual(course.Id, returned.Courses.Single().Id);
        Assert.AreEqual(course.Name, returned.Courses.Single().Name);
    }

    [TestMethod]
    [DataRow(Roles.Admin)]
    [DataRow(Roles.User)]
    public async Task GetById_WhenMissing_ReturnsNotFound(string role)
    {
        await SignInAsync(role);
        var response = await Client.GetAsync($"/api/v1/students/{Guid.NewGuid()}");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Subscribe_PersistsCourseSubscriptionAndDoesNotDuplicateIt()
    {
        var student = await SeedStudentAsync();
        var course = await SeedCourseAsync();
        var url = $"/api/v1/students/{student.Id}/courses/{course.Id}";

        var response = await Client.PostAsync(url, null);
        var repeated = await Client.PostAsync(url, null);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, repeated.StatusCode);
        var updated = await repeated.Content.ReadFromJsonAsync<StudentResponse>();
        Assert.IsNotNull(updated);
        Assert.AreEqual(course.Id, updated.Courses.Single().Id);
        await using var db = Database.CreateContext();
        var saved = await db.Students.AsNoTracking().Include(value => value.Courses).SingleAsync(value => value.Id == student.Id);
        Assert.AreEqual(course.Id, saved.Courses.Single().Id);
    }

    [TestMethod]
    public async Task Subscribe_WhenStudentIsMissing_ReturnsNotFound()
    {
        var course = await SeedCourseAsync();

        var response = await Client.PostAsync($"/api/v1/students/{Guid.NewGuid()}/courses/{course.Id}", null);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Subscribe_WhenCourseIsMissing_ReturnsNotFoundWithoutChangingSubscriptions()
    {
        var student = await SeedStudentAsync();

        var response = await Client.PostAsync($"/api/v1/students/{student.Id}/courses/{Guid.NewGuid()}", null);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Database.CreateContext();
        var saved = await db.Students.AsNoTracking().Include(value => value.Courses).SingleAsync(value => value.Id == student.Id);
        Assert.IsEmpty(saved.Courses);
    }
}
