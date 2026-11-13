using Microsoft.AspNetCore.Mvc;
using Moq;
using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Controllers;
using StudentServices.Api.Services;

namespace StudentServices.Api.Tests;

[TestClass]
public sealed class StudentsControllerTests
{
    private readonly Mock<IStudentsService> _service = new(MockBehavior.Strict);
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
    public async Task GetAll_ReturnsOkWithStudents(bool hasStudents)
    {
        StudentResponse[] students = hasStudents ? [CreateStudent()] : [];
        _service.Setup(service => service.GetAllAsync(_cancellation.Token)).ReturnsAsync(students);
        var controller = new StudentsController(_service.Object);

        var response = await controller.GetAll(_cancellation.Token);

        var result = Assert.IsInstanceOfType<OkObjectResult>(response.Result);
        Assert.AreEqual(200, result.StatusCode);
        Assert.AreSame(students, result.Value);
        _service.Verify(service => service.GetAllAsync(_cancellation.Token), Times.Once);
    }

    [TestMethod]
    public async Task GetById_WhenFound_ReturnsOkWithStudentAndCourses()
    {
        var student = CreateStudent();
        _service.Setup(service => service.GetByIdAsync(student.Id, _cancellation.Token)).ReturnsAsync(student);
        var controller = new StudentsController(_service.Object);

        var response = await controller.GetById(student.Id, _cancellation.Token);

        var result = Assert.IsInstanceOfType<OkObjectResult>(response.Result);
        Assert.AreSame(student, result.Value);
        _service.Verify(service => service.GetByIdAsync(student.Id, _cancellation.Token), Times.Once);
    }

    [TestMethod]
    public async Task GetById_WhenMissing_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        _service.Setup(service => service.GetByIdAsync(id, _cancellation.Token)).ReturnsAsync((StudentResponse?)null);
        var controller = new StudentsController(_service.Object);

        var response = await controller.GetById(id, _cancellation.Token);

        Assert.IsInstanceOfType<NotFoundResult>(response.Result);
        _service.Verify(service => service.GetByIdAsync(id, _cancellation.Token), Times.Once);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Create_WhenSuccessful_ReturnsCreatedAtStudentRoute(bool hasCourses)
    {
        var student = CreateStudent(hasCourses);
        var request = new CreateStudentRequest
        {
            FirstName = student.FirstName,
            LastName = student.LastName,
            Department = student.Department,
            DateOfBirth = student.DateOfBirth,
            CourseIds = student.Courses.Select(course => course.Id).ToArray()
        };
        _service.Setup(service => service.AddAsync(request, _cancellation.Token)).ReturnsAsync(student);
        var controller = new StudentsController(_service.Object);

        var response = await controller.Create(request, _cancellation.Token);

        var result = Assert.IsInstanceOfType<CreatedAtActionResult>(response.Result);
        Assert.AreEqual(201, result.StatusCode);
        Assert.AreEqual(nameof(StudentsController.GetById), result.ActionName);
        Assert.IsNotNull(result.RouteValues);
        Assert.AreEqual(student.Id, result.RouteValues["id"]);
        Assert.AreSame(student, result.Value);
        _service.Verify(service => service.AddAsync(request, _cancellation.Token), Times.Once);
    }

    [TestMethod]
    public async Task Create_WhenCourseIdsAreUnknown_ReturnsBadRequest()
    {
        var request = new CreateStudentRequest
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Department = "Computing",
            DateOfBirth = new DateOnly(2000, 12, 10),
            CourseIds = [Guid.NewGuid()]
        };
        _service.Setup(service => service.AddAsync(request, _cancellation.Token)).ReturnsAsync((StudentResponse?)null);
        var controller = new StudentsController(_service.Object);

        var response = await controller.Create(request, _cancellation.Token);

        var result = Assert.IsInstanceOfType<BadRequestObjectResult>(response.Result);
        Assert.AreEqual(400, result.StatusCode);
        var problem = Assert.IsInstanceOfType<ProblemDetails>(result.Value);
        Assert.AreEqual("One or more course IDs do not exist.", problem.Title);
        _service.Verify(service => service.AddAsync(request, _cancellation.Token), Times.Once);
    }

    [TestMethod]
    public async Task Subscribe_WhenSuccessful_ReturnsOkWithStudent()
    {
        var student = CreateStudent();
        var courseId = student.Courses.Single().Id;
        _service.Setup(service => service.SubscribeAsync(student.Id, courseId, _cancellation.Token)).ReturnsAsync(student);
        var controller = new StudentsController(_service.Object);

        var response = await controller.Subscribe(student.Id, courseId, _cancellation.Token);

        var result = Assert.IsInstanceOfType<OkObjectResult>(response.Result);
        Assert.AreSame(student, result.Value);
        _service.Verify(service => service.SubscribeAsync(student.Id, courseId, _cancellation.Token), Times.Once);
    }

    [TestMethod]
    public async Task Subscribe_WhenStudentOrCourseIsMissing_ReturnsNotFound()
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        _service.Setup(service => service.SubscribeAsync(studentId, courseId, _cancellation.Token)).ReturnsAsync((StudentResponse?)null);
        var controller = new StudentsController(_service.Object);

        var response = await controller.Subscribe(studentId, courseId, _cancellation.Token);

        var result = Assert.IsInstanceOfType<NotFoundObjectResult>(response.Result);
        Assert.AreEqual(404, result.StatusCode);
        var problem = Assert.IsInstanceOfType<ProblemDetails>(result.Value);
        Assert.AreEqual("Student or course not found.", problem.Title);
        _service.Verify(service => service.SubscribeAsync(studentId, courseId, _cancellation.Token), Times.Once);
    }

    private static StudentResponse CreateStudent(bool hasCourses = true) => new()
    {
        Id = Guid.NewGuid(),
        FirstName = "Ada",
        LastName = "Lovelace",
        Department = "Computing",
        DateOfBirth = new DateOnly(2000, 12, 10),
        Courses = hasCourses ? [new CourseResponse { Id = Guid.NewGuid(), Name = "Algorithms" }] : []
    };
}
