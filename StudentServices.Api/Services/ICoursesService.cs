using StudentServices.Api.Contracts.Responses;

namespace StudentServices.Api.Services;

public interface ICoursesService
{
    Task<CourseResponse[]> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CourseResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
