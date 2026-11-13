using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Models;

namespace StudentServices.Api.IntegrationTests;

[TestClass]
[TestCategory("Integration")]
public sealed class RoleAuthorizationIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    [DataRow(Roles.Admin, "GET", "/api/v1/students", HttpStatusCode.OK)]
    [DataRow(Roles.Admin, "GET", "/api/v1/students/{studentId}", HttpStatusCode.OK)]
    [DataRow(Roles.Admin, "GET", "/api/v1/courses", HttpStatusCode.OK)]
    [DataRow(Roles.Admin, "GET", "/api/v1/courses/{courseId}", HttpStatusCode.OK)]
    [DataRow(Roles.Admin, "POST", "/api/v1/students", HttpStatusCode.Created)]
    [DataRow(Roles.Admin, "POST", "/api/v1/students/{studentId}/courses/{courseId}", HttpStatusCode.OK)]
    [DataRow(Roles.User, "GET", "/api/v1/students", HttpStatusCode.OK)]
    [DataRow(Roles.User, "GET", "/api/v1/students/{studentId}", HttpStatusCode.OK)]
    [DataRow(Roles.User, "GET", "/api/v1/courses", HttpStatusCode.OK)]
    [DataRow(Roles.User, "GET", "/api/v1/courses/{courseId}", HttpStatusCode.OK)]
    [DataRow(Roles.User, "POST", "/api/v1/students", HttpStatusCode.Forbidden)]
    [DataRow(Roles.User, "POST", "/api/v1/students/{studentId}/courses/{courseId}", HttpStatusCode.Forbidden)]
    [DataRow(null, "GET", "/api/v1/students", HttpStatusCode.Unauthorized)]
    [DataRow(null, "GET", "/api/v1/students/{studentId}", HttpStatusCode.Unauthorized)]
    [DataRow(null, "GET", "/api/v1/courses", HttpStatusCode.Unauthorized)]
    [DataRow(null, "GET", "/api/v1/courses/{courseId}", HttpStatusCode.Unauthorized)]
    [DataRow(null, "POST", "/api/v1/students", HttpStatusCode.Unauthorized)]
    [DataRow(null, "POST", "/api/v1/students/{studentId}/courses/{courseId}", HttpStatusCode.Unauthorized)]
    public async Task Endpoint_EnforcesRolePermissions(string? role, string method, string path, HttpStatusCode expectedStatus)
    {
        if (role is null)
            Client.DefaultRequestHeaders.Authorization = null;
        else
            await SignInAsync(role);
        var course = await SeedCourseAsync();
        var student = await SeedStudentAsync();
        var url = path.Replace("{studentId}", student.Id.ToString()).Replace("{courseId}", course.Id.ToString());
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        var isCreate = method == "POST" && path == "/api/v1/students";
        var isSubscribe = method == "POST" && path.EndsWith("/courses/{courseId}", StringComparison.Ordinal);
        if (isCreate) request.Content = JsonContent.Create(CreateRequest(course.Id));

        using var response = await Client.SendAsync(request);

        Assert.AreEqual(expectedStatus, response.StatusCode, $"{role ?? "anonymous"}: {method} {path}");
        await using var db = Database.CreateContext();
        var writesAllowed = role == Roles.Admin;
        Assert.AreEqual(isCreate && writesAllowed ? 2 : 1,
            await db.Students.CountAsync(value => value.FirstName == Database.DataPrefix),
            "Rejected writes and GET requests must not create students.");
        var saved = await db.Students.Include(value => value.Courses).SingleAsync(value => value.Id == student.Id);
        Assert.HasCount(isSubscribe && writesAllowed ? 1 : 0, saved.Courses,
            "Rejected writes and GET requests must not change course subscriptions.");
    }
}
