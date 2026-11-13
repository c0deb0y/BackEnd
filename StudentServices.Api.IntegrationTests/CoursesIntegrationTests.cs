using System.Net.Http.Json;
using System.Net;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Models;

namespace StudentServices.Api.IntegrationTests;

[TestClass]
[TestCategory("Integration")]
public sealed class CoursesIntegrationTests : IntegrationTestBase
{
    [TestMethod]
    [DataRow(Roles.Admin)]
    [DataRow(Roles.User)]
    public async Task GetAll_ReturnsDatabaseCoursesInNameOrder(string role)
    {
        await SignInAsync(role);
        var second = await SeedCourseAsync("Zoology");
        var first = await SeedCourseAsync("Algorithms");

        var response = await Client.GetAsync("/api/v1/courses");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var courses = await response.Content.ReadFromJsonAsync<CourseResponse[]>();
        Assert.IsNotNull(courses);
        var seeded = courses.Where(course => course.Name.StartsWith(Database.DataPrefix)).ToArray();
        CollectionAssert.AreEqual(new[] { first.Id, second.Id }, seeded.Select(course => course.Id).ToArray());
        Assert.AreNotEqual(Guid.Empty, first.Id);
        Assert.AreNotEqual(first.Id, second.Id);
    }

    [TestMethod]
    [DataRow(Roles.Admin)]
    [DataRow(Roles.User)]
    public async Task GetById_ReturnsCourseFromDatabase(string role)
    {
        await SignInAsync(role);
        var course = await SeedCourseAsync();

        var response = await Client.GetAsync($"/api/v1/courses/{course.Id}");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var returned = await response.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.IsNotNull(returned);
        Assert.AreEqual(course.Id, returned.Id);
        Assert.AreEqual(course.Name, returned.Name);
    }

    [TestMethod]
    [DataRow(Roles.Admin)]
    [DataRow(Roles.User)]
    public async Task GetById_WhenMissing_ReturnsNotFound(string role)
    {
        await SignInAsync(role);
        var response = await Client.GetAsync($"/api/v1/courses/{Guid.NewGuid()}");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Post_ReturnsMethodNotAllowed_BecauseCoursesAreReadOnly()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/courses", new { name = Database.DataPrefix });

        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }
}
