using AutoMapper;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Models;

namespace StudentServices.Api.Mapping;

public sealed class CourseMappingProfile : Profile
{
    public CourseMappingProfile()
    {
        CreateMap<Course, CourseResponse>();
    }
}
