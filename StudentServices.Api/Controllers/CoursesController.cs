using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentServices.Api.Models;
using StudentServices.Api.Services;

namespace StudentServices.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Admin + "," + Roles.User)]
[Route("api/v1/courses")]
public sealed class CoursesController(ICoursesService coursesService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<Course[]>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await coursesService.GetAllAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Course>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var course = await coursesService.GetByIdAsync(id, cancellationToken);
        if (course is null)
        {
            return NotFound();
        }

        return Ok(course);
    }
}
