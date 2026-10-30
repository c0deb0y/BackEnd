using Microsoft.AspNetCore.Mvc;
using StudentServices.Api.Models;
using StudentServices.Api.Services;

namespace StudentServices.Api.Controllers;

[ApiController]
[Route("api/v1/students")]
public sealed class StudentsController(StudentStore students) : ControllerBase
{
    [HttpGet]
    public ActionResult<Student[]> GetAll()
    {
        return Ok(students.GetAll());
    }

    [HttpGet("{id:guid}")]
    public ActionResult<Student> GetById(Guid id)
    {
        var student = students.GetById(id);
        if (student is null)
        {
            return NotFound();
        }

        return Ok(student);
    }

    [HttpPost]
    public ActionResult<Student> Create(CreateStudentRequest request)
    {
        var student = students.Add(request);
        return CreatedAtAction(nameof(GetById), new { id = student.Id }, student);
    }
}
