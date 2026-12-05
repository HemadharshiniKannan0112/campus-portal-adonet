using CampusPortal.Api.DTOs;
using CampusPortal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DepartmentsController : ControllerBase
{
    private readonly IDashboardService _service;
    public DepartmentsController(IDashboardService service) => _service = service;

    /// <summary>All departments with their course count and total credits.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DepartmentDto>>> GetAll() => Ok(await _service.GetDepartmentsAsync());
}
