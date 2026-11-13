using AutoMapper;
using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Models;

namespace StudentServices.Api.Mapping;

public sealed class StudentMappingProfile : Profile
{
    public StudentMappingProfile()
    {
        CreateMap<CreateStudentRequest, Student>()
            .ForMember(student => student.Id, options => options.Ignore())
            .ForMember(student => student.Courses, options => options.Ignore())
            .ForMember(student => student.FirstName, options => options.MapFrom(request => request.FirstName.Trim()))
            .ForMember(student => student.LastName, options => options.MapFrom(request => request.LastName.Trim()))
            .ForMember(student => student.Department, options => options.MapFrom(request => request.Department.Trim()))
            .ForMember(student => student.DateOfBirth, options => options.MapFrom(request => request.DateOfBirth!.Value));

        CreateMap<Student, StudentResponse>();
    }
}
