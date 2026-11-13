using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Mapping;
using StudentServices.Api.Models;

namespace StudentServices.Api.Tests;

[TestClass]
public sealed class MappingProfileTests
{
    private static ServiceProvider CreateServices() => new ServiceCollection()
        .AddLogging()
        .AddAutoMapper(options => { }, typeof(StudentMappingProfile).Assembly)
        .BuildServiceProvider();

    [TestMethod]
    public void MappingConfiguration_IsValid()
    {
        using var services = CreateServices();
        services.GetRequiredService<IMapper>().ConfigurationProvider.AssertConfigurationIsValid();
    }

    [TestMethod]
    public void RequestMapping_PreservesEntityIdentityAndRelationships()
    {
        using var services = CreateServices();
        var mapper = services.GetRequiredService<IMapper>();
        var id = Guid.NewGuid();
        var course = new Course { Id = Guid.NewGuid(), Name = "Algorithms" };
        var student = new Student { Id = id, Courses = [course] };
        var request = new CreateStudentRequest
        {
            FirstName = " Ada ", LastName = " Lovelace ", Department = " Computing ",
            DateOfBirth = new DateOnly(2000, 12, 10), CourseIds = [Guid.NewGuid()]
        };

        mapper.Map(request, student);

        Assert.AreEqual(id, student.Id);
        Assert.AreEqual("Ada", student.FirstName);
        Assert.AreEqual("Lovelace", student.LastName);
        Assert.AreEqual("Computing", student.Department);
        Assert.AreEqual(request.DateOfBirth.Value, student.DateOfBirth);
        Assert.AreSame(course, student.Courses.Single());
    }
}
