using AutoMapper;
using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Data;

namespace StudentServices.Api.Services;

public sealed class CoursesService(StudentDbContext dbContext, IMapper mapper) : ICoursesService
{
    public async Task<CourseResponse[]> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var courses = await dbContext.Courses
            .AsNoTracking()
            .OrderBy(course => course.Name)
            .ThenBy(course => course.Id)
            .ToArrayAsync(cancellationToken);
        return mapper.Map<CourseResponse[]>(courses);
    }

    public async Task<CourseResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .AsNoTracking()
            .SingleOrDefaultAsync(course => course.Id == id, cancellationToken);
        return course is null ? null : mapper.Map<CourseResponse>(course);
    }
}
