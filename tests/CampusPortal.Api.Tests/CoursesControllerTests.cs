using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using CampusPortal.Api.Controllers;
using CampusPortal.Api.DTOs;
using CampusPortal.Api.Exceptions;
using CampusPortal.Api.Models;
using CampusPortal.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace CampusPortal.Api.Tests;

/// <summary>Unit tests for CoursesController: HTTP results and role-based access rules.</summary>
public class CoursesControllerTests
{
    private readonly Mock<ICourseService> _service = new();

    private CoursesController CreateController(string role, int userId = 1)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim("role", role)
        }, "TestAuth", "name", "role");

        return new CoursesController(_service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    private static CourseDto Dto(int id = 1) => new() { CourseId = id, CourseCode = "CSE101", Title = "Intro", DepartmentName = "CSE" };

    [Fact]
    public async Task GetAll_ReturnsOkWithCourses()
    {
        _service.Setup(s => s.GetAllAsync(null, null)).ReturnsAsync(new List<CourseDto> { Dto(1), Dto(2) });
        var controller = CreateController(Roles.Student);

        var result = await controller.GetAll(null, null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var list = Assert.IsAssignableFrom<IEnumerable<CourseDto>>(ok.Value);
        Assert.Equal(2, list.Count());
    }

    [Fact]
    public async Task Create_AsTeacher_ReturnsCreatedAndPassesUserId()
    {
        var request = TestData.ValidRequest();
        _service.Setup(s => s.CreateAsync(request, 7)).ReturnsAsync(Dto(15));
        var controller = CreateController(Roles.Teacher, userId: 7);

        var result = await controller.Create(request);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(CoursesController.GetById), created.ActionName);
        Assert.Equal(15, ((CourseDto)created.Value!).CourseId);
        _service.Verify(s => s.CreateAsync(request, 7), Times.Once);
    }

    [Fact]
    public async Task Update_ReturnsOkWithUpdatedCourse()
    {
        var request = TestData.ValidRequest();
        _service.Setup(s => s.UpdateAsync(4, request)).ReturnsAsync(Dto(4));
        var controller = CreateController(Roles.Teacher);

        var result = await controller.Update(4, request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(4, ((CourseDto)ok.Value!).CourseId);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        var controller = CreateController(Roles.Teacher);

        var result = await controller.Delete(3);

        Assert.IsType<NoContentResult>(result);
        _service.Verify(s => s.DeleteAsync(3), Times.Once);
    }

    [Fact]
    public async Task GetById_WhenServiceThrowsNotFound_ExceptionBubblesToMiddleware()
    {
        _service.Setup(s => s.GetByIdAsync(99)).ThrowsAsync(new NotFoundException("Course with id 99 was not found."));
        var controller = CreateController(Roles.Student);

        await Assert.ThrowsAsync<NotFoundException>(() => controller.GetById(99));
    }

    // ---------- Role-based access (Students read, Teachers CRUD) ----------

    [Theory]
    [InlineData(nameof(CoursesController.Create))]
    [InlineData(nameof(CoursesController.Update))]
    [InlineData(nameof(CoursesController.Delete))]
    public void WriteActions_AreRestrictedToTeachers(string action)
    {
        var attr = typeof(CoursesController).GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attr);
        Assert.Equal(Roles.Teacher, attr!.Roles);
        Assert.DoesNotContain(Roles.Student, attr.Roles!);
    }

    [Theory]
    [InlineData(nameof(CoursesController.GetAll))]
    [InlineData(nameof(CoursesController.GetById))]
    public void ReadActions_AreAvailableToStudentsAndTeachers(string action)
    {
        var classAttr = typeof(CoursesController).GetCustomAttribute<AuthorizeAttribute>();
        var methodAttr = typeof(CoursesController).GetMethod(action)!.GetCustomAttribute<AuthorizeAttribute>();

        Assert.Null(methodAttr); // no extra restriction on the read actions
        Assert.NotNull(classAttr);
        Assert.Contains(Roles.Student, classAttr!.Roles!);
        Assert.Contains(Roles.Teacher, classAttr.Roles!);
    }
}
