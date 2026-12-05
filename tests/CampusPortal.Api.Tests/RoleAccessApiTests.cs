using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CampusPortal.Api.Models;
using CampusPortal.Api.Repositories;
using CampusPortal.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace CampusPortal.Api.Tests;

/// <summary>
/// Role-based access through the real HTTP pipeline (routing, JWT authentication, [Authorize] roles).
/// The ADO.NET repositories are replaced with Moq mocks, so no SQL Server is needed.
/// </summary>
public class RoleAccessApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly Mock<ICourseRepository> _courses = new();
    private readonly Mock<IDepartmentRepository> _departments = new();
    private readonly WebApplicationFactory<Program> _factory;

    public RoleAccessApiTests(WebApplicationFactory<Program> factory)
    {
        _courses.Setup(r => r.GetAllAsync(It.IsAny<string?>(), It.IsAny<int?>()))
                .ReturnsAsync(new List<Course> { TestData.Course(1, "CSE101") });
        _courses.Setup(r => r.GetByIdAsync(It.IsAny<int>())).ReturnsAsync(TestData.Course(1, "CSE330"));
        _courses.Setup(r => r.AddAsync(It.IsAny<Course>())).ReturnsAsync(1);
        _courses.Setup(r => r.UpdateAsync(It.IsAny<Course>())).ReturnsAsync(true);
        _courses.Setup(r => r.DeleteAsync(It.IsAny<int>())).ReturnsAsync(true);
        _departments.Setup(r => r.ExistsAsync(It.IsAny<int>())).ReturnsAsync(true);

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICourseRepository>();
                services.RemoveAll<IDepartmentRepository>();
                services.AddScoped(_ => _courses.Object);
                services.AddScoped(_ => _departments.Object);
            });
        });
    }

    private HttpClient ClientFor(string? role)
    {
        var client = _factory.CreateClient();
        if (role is null) return client;

        var tokens = _factory.Services.GetRequiredService<ITokenService>();
        var (token, _) = tokens.CreateToken(new User { UserId = 1, FullName = "Test " + role, Email = "t@campus.edu", Designation = role });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static object NewCourse => new
    {
        courseCode = "CSE330", title = "Cloud Computing", credits = 3, capacity = 60,
        instructorName = "Dr. Meera Raman", startDate = "2027-02-01", departmentId = 1
    };

    [Fact]
    public async Task Anonymous_CannotReadCourses_Returns401()
    {
        var response = await ClientFor(null).GetAsync("/api/courses");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Roles.Student)]
    [InlineData(Roles.Teacher)]
    public async Task StudentsAndTeachers_CanReadCourses(string role)
    {
        var response = await ClientFor(role).GetAsync("/api/courses");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotCreateUpdateOrDelete_Returns403()
    {
        var client = ClientFor(Roles.Student);

        var create = await client.PostAsJsonAsync("/api/courses", NewCourse);
        var update = await client.PutAsJsonAsync("/api/courses/1", NewCourse);
        var delete = await client.DeleteAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        _courses.Verify(r => r.AddAsync(It.IsAny<Course>()), Times.Never);
        _courses.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Teacher_CanCreateUpdateAndDelete()
    {
        var client = ClientFor(Roles.Teacher);

        var create = await client.PostAsJsonAsync("/api/courses", NewCourse);
        var update = await client.PutAsJsonAsync("/api/courses/1", NewCourse);
        var delete = await client.DeleteAsync("/api/courses/1");

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    [Fact]
    public async Task Teacher_InvalidCourse_Returns400()
    {
        var response = await ClientFor(Roles.Teacher).PostAsJsonAsync("/api/courses", new { courseCode = "", credits = 99 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
