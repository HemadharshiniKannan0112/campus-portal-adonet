using CampusPortal.Api.DTOs;
using CampusPortal.Api.Models;
using CampusPortal.Api.Repositories;

namespace CampusPortal.Api.Services;

public interface IDashboardService
{
    Task<DashboardStatsDto> GetStatsAsync();
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync();
}

public class DashboardService : IDashboardService
{
    private readonly ICourseRepository _courses;
    private readonly IDepartmentRepository _departments;
    private readonly IUserRepository _users;

    public DashboardService(ICourseRepository courses, IDepartmentRepository departments, IUserRepository users)
    {
        _courses = courses;
        _departments = departments;
        _users = users;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync() =>
        (await _departments.GetAllWithStatsAsync()).Select(d => d.ToDto()).ToList();

    public async Task<DashboardStatsDto> GetStatsAsync()
    {
        var courses = await _courses.GetAllAsync();
        var departments = await GetDepartmentsAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return new DashboardStatsDto
        {
            TotalCourses = courses.Count,
            TotalDepartments = departments.Count,
            TotalCapacity = courses.Sum(c => c.Capacity),
            TotalTeachers = await _users.CountByDesignationAsync(Roles.Teacher),
            TotalStudents = await _users.CountByDesignationAsync(Roles.Student),
            Departments = departments,
            UpcomingCourses = courses.Where(c => c.StartDate >= today)
                                     .OrderBy(c => c.StartDate).Take(5)
                                     .Select(c => c.ToDto()).ToList()
        };
    }
}
