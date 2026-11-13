using AutoMapper;
using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Data;
using StudentServices.Api.Models;

namespace StudentServices.Api.Services;

public sealed class StudentsService(StudentDbContext dbContext, IMapper mapper) : IStudentsService
{
    public async Task<StudentResponse[]> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var students = await dbContext.Students
            .AsNoTracking()
            .Include(student => student.Courses.OrderBy(course => course.Name).ThenBy(course => course.Id))
            .OrderBy(student => student.LastName)
            .ThenBy(student => student.FirstName)
            .ToArrayAsync(cancellationToken);
        return mapper.Map<StudentResponse[]>(students);
    }

    public async Task<StudentResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var student = await dbContext.Students
            .AsNoTracking()
            .Include(student => student.Courses.OrderBy(course => course.Name).ThenBy(course => course.Id))
            .SingleOrDefaultAsync(student => student.Id == id, cancellationToken);
        return student is null ? null : mapper.Map<StudentResponse>(student);
    }

    public async Task<StudentResponse?> AddAsync(CreateStudentRequest request, CancellationToken cancellationToken = default)
    {
        var courseIds = request.CourseIds.Distinct().ToArray();
        var courses = await dbContext.Courses
            .Where(course => courseIds.Contains(course.Id))
            .OrderBy(course => course.Name)
            .ThenBy(course => course.Id)
            .ToListAsync(cancellationToken);
        if (courses.Count != courseIds.Length)
        {
            return null;
        }

        var student = mapper.Map<Student>(request);
        student.Courses = courses;

        dbContext.Students.Add(student);
        await dbContext.SaveChangesAsync(cancellationToken);
        return mapper.Map<StudentResponse>(student);
    }

    public async Task<StudentResponse?> SubscribeAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default)
    {
        var student = await dbContext.Students
            .Include(student => student.Courses.OrderBy(course => course.Name).ThenBy(course => course.Id))
            .SingleOrDefaultAsync(student => student.Id == studentId, cancellationToken);
        if (student is null)
        {
            return null;
        }

        var course = await dbContext.Courses.FindAsync([courseId], cancellationToken);
        if (course is null)
        {
            return null;
        }

        if (student.Courses.All(existing => existing.Id != courseId))
        {
            student.Courses.Add(course);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        student.Courses = student.Courses.OrderBy(course => course.Name).ThenBy(course => course.Id).ToList();
        return mapper.Map<StudentResponse>(student);
    }
}
