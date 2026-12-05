using System.IdentityModel.Tokens.Jwt;
using CampusPortal.Api.DTOs;
using CampusPortal.Api.Models;
using CampusPortal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusPortal.Api.Controllers;

/// <summary>
/// Course records. Read: Students and Teachers. Create / Update / Delete: Teachers only.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.Student + "," + Roles.Teacher)]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _service;
    public CoursesController(ICourseService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseDto>>> GetAll([FromQuery] string? search, [FromQuery] int? departmentId) =>
        Ok(await _service.GetAllAsync(search, departmentId));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseDto>> GetById(int id) => Ok(await _service.GetByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<CourseDto>> Create([FromBody] CourseRequest request)
    {
        var created = await _service.CreateAsync(request, CurrentUserId());
        return CreatedAtAction(nameof(GetById), new { id = created.CourseId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<CourseDto>> Update(int id, [FromBody] CourseRequest request) =>
        Ok(await _service.UpdateAsync(id, request));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }

    private int? CurrentUserId() =>
        int.TryParse(User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : null;
}
