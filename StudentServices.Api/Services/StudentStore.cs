using System.Collections.Concurrent;
using StudentServices.Api.Models;

namespace StudentServices.Api.Services;

public sealed class StudentStore
{
    private readonly ConcurrentDictionary<Guid, Student> _students = new();

    public Student[] GetAll()
    {
        return _students.Values
            .OrderBy(student => student.LastName)
            .ThenBy(student => student.FirstName)
            .ToArray();
    }

    public Student? GetById(Guid id)
    {
        return _students.GetValueOrDefault(id);
    }

    public Student Add(CreateStudentRequest request)
    {
        var student = new Student(
            Guid.NewGuid(),
            request.FirstName.Trim(),
            request.LastName.Trim(),
            request.Department.Trim(),
            request.DateOfBirth!.Value);

        _students[student.Id] = student;
        return student;
    }
}
