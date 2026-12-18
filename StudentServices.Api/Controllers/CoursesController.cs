using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentServices.Api.Contracts.Responses;
using StudentServices.Api.Models;
using StudentServices.Api.Services;

namespace StudentServices.Api.Controllers;

//Another stupid comment

[ApiController]
[Route("api/v1/courses")]
public sealed class CoursesController(ICoursesService coursesService) : ControllerBase
{
    [Authorize(Roles = Roles.Admin + "," + Roles.User)]
    [HttpGet]
    public async Task<ActionResult<CourseResponse[]>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await coursesService.GetAllAsync(cancellationToken));
    }

    [Authorize(Roles = Roles.Admin + "," + Roles.User)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CourseResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var course = await coursesService.GetByIdAsync(id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        return Ok(course);
    }
}
