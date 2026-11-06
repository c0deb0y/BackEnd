using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Data;
using StudentServices.Api.Models;

namespace StudentServices.Api.Services;

public sealed class CoursesService(StudentDbContext dbContext) : ICoursesService
{
    public Task<Course[]> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.Courses
            .AsNoTracking()
            .OrderBy(course => course.Name)
            .ThenBy(course => course.Id)
            .ToArrayAsync(cancellationToken);
    }

    public Task<Course?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Courses
            .AsNoTracking()
            .SingleOrDefaultAsync(course => course.Id == id, cancellationToken);
    }
}
