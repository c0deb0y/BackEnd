using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Controllers;
using StudentServices.Api.Services;

namespace StudentServices.Api.Tests;

[TestClass]
public sealed class CoursesControllerTests
{
    private readonly Mock<ICoursesService> _service = new(MockBehavior.Strict);
    private readonly CancellationTokenSource _cancellation = new();

    [TestCleanup]
    public void Cleanup()
    {
        _cancellation.Dispose();
        _service.VerifyAll();
        _service.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task GetAll_ReturnsOkWithCourses(bool hasCourses)
    {
        CourseResponse[] courses = hasCourses ? [new CourseResponse { Id = Guid.NewGuid(), Name = "Algorithms" }] : [];
        _service.Setup(service => service.GetAllAsync(_cancellation.Token)).ReturnsAsync(courses);
        var controller = new CoursesController(_service.Object);

        var response = await controller.GetAll(_cancellation.Token);

        var result = Assert.IsInstanceOfType<OkObjectResult>(response.Result);
        Assert.AreEqual(200, result.StatusCode);
        Assert.AreSame(courses, result.Value);
        _service.Verify(service => service.GetAllAsync(_cancellation.Token), Times.Once);
    }

    [TestMethod]
    public async Task GetById_WhenFound_ReturnsOkWithCourse()
    {
        var course = new CourseResponse { Id = Guid.NewGuid(), Name = "Algorithms" };
        _service.Setup(service => service.GetByIdAsync(course.Id, _cancellation.Token)).ReturnsAsync(course);
        var controller = new CoursesController(_service.Object);

        var response = await controller.GetById(course.Id, _cancellation.Token);

        var result = Assert.IsInstanceOfType<OkObjectResult>(response.Result);
        Assert.AreSame(course, result.Value);
        _service.Verify(service => service.GetByIdAsync(course.Id, _cancellation.Token), Times.Once);
    }

    [TestMethod]
    public async Task GetById_WhenMissing_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        _service.Setup(service => service.GetByIdAsync(id, _cancellation.Token)).ReturnsAsync((CourseResponse?)null);
        var controller = new CoursesController(_service.Object);

        var response = await controller.GetById(id, _cancellation.Token);

        Assert.IsInstanceOfType<NotFoundResult>(response.Result);
        _service.Verify(service => service.GetByIdAsync(id, _cancellation.Token), Times.Once);
    }
}
