using StudentServices.Api.Models;

namespace StudentServices.Api.Services;

public interface IStudentsService
{
    Task<Student[]> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Student?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Student?> AddAsync(CreateStudentRequest request, CancellationToken cancellationToken = default);
    Task<Student?> SubscribeAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default);
}
