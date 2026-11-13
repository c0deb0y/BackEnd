using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Contracts.Responses;

namespace StudentServices.Api.Services;

public interface IStudentsService
{
    Task<StudentResponse[]> GetAllAsync(CancellationToken cancellationToken = default);
    Task<StudentResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<StudentResponse?> AddAsync(CreateStudentRequest request, CancellationToken cancellationToken = default);
    Task<StudentResponse?> SubscribeAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default);
}
