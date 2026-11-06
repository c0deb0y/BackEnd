using StudentServices.Api.Models;

namespace StudentServices.Api.Services;

public interface ICoursesService
{
    Task<Course[]> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Course?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
