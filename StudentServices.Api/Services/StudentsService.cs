using Microsoft.EntityFrameworkCore;
using StudentServices.Api.Data;
using StudentServices.Api.Models;

namespace StudentServices.Api.Services;

public sealed class StudentsService(StudentDbContext dbContext) : IStudentsService
{
    public Task<Student[]> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.Students
            .AsNoTracking()
            .Include(student => student.Courses.OrderBy(course => course.Name).ThenBy(course => course.Id))
            .OrderBy(student => student.LastName)
            .ThenBy(student => student.FirstName)
            .ToArrayAsync(cancellationToken);
    }

    public Task<Student?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Students
            .AsNoTracking()
            .Include(student => student.Courses.OrderBy(course => course.Name).ThenBy(course => course.Id))
            .SingleOrDefaultAsync(student => student.Id == id, cancellationToken);
    }

    public async Task<Student?> AddAsync(CreateStudentRequest request, CancellationToken cancellationToken = default)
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

        var student = new Student
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Department = request.Department.Trim(),
            DateOfBirth = request.DateOfBirth!.Value,
            Courses = courses
        };

        dbContext.Students.Add(student);
        await dbContext.SaveChangesAsync(cancellationToken);
        return student;
    }

    public async Task<Student?> SubscribeAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default)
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
        return student;
    }
}
