using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentServices.Api.Contracts.Requests;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Models;
using StudentServices.Api.Services;

namespace StudentServices.Api.Controllers;

[ApiController]
[Route("api/v1/students")]
public sealed class StudentsController(IStudentsService studentsService) : ControllerBase
{
    [Authorize(Roles = Roles.Admin + "," + Roles.User)]
    [HttpGet]
    public async Task<ActionResult<StudentResponse[]>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await studentsService.GetAllAsync(cancellationToken));
    }

    [Authorize(Roles = Roles.Admin + "," + Roles.User)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudentResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var student = await studentsService.GetByIdAsync(id, cancellationToken);
        if (student is null)
        {
            return NotFound();
        }

        return Ok(student);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<ActionResult<StudentResponse>> Create(CreateStudentRequest request, CancellationToken cancellationToken)
    {
        var student = await studentsService.AddAsync(request, cancellationToken);
        if (student is null)
        {
            return BadRequest(new ProblemDetails { Title = "One or more course IDs do not exist." });
        }

        return CreatedAtAction(nameof(GetById), new { id = student.Id }, student);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("{id:guid}/courses/{courseId:guid}")]
    public async Task<ActionResult<StudentResponse>> Subscribe(Guid id, Guid courseId, CancellationToken cancellationToken)
    {
        var student = await studentsService.SubscribeAsync(id, courseId, cancellationToken);
        if (student is null)
        {
            return NotFound(new ProblemDetails { Title = "Student or course not found." });
        }

        return Ok(student);
    }
}
