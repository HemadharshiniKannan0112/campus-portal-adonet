using CampusPortal.Api.DTOs;
using CampusPortal.Api.Models;

namespace CampusPortal.Api.Services;

/// <summary>Maps models to DTOs so the API never exposes password hashes or internal fields.</summary>
public static class Mapping
{
    public static CourseDto ToDto(this Course c) => new()
    {
        CourseId = c.CourseId,
        CourseCode = c.CourseCode,
        Title = c.Title,
        Description = c.Description,
        Credits = c.Credits,
        Capacity = c.Capacity,
        InstructorName = c.InstructorName,
        StartDate = c.StartDate,
        DepartmentId = c.DepartmentId,
        DepartmentName = c.DepartmentName,
        DepartmentCode = c.DepartmentCode,
        CreatedBy = c.CreatedBy,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt
    };

    public static UserDto ToDto(this User u) => new()
    {
        UserId = u.UserId,
        FullName = u.FullName,
        DateOfBirth = u.DateOfBirth,
        Designation = u.Designation,
        Email = u.Email,
        CreatedAt = u.CreatedAt
    };

    public static DepartmentDto ToDto(this Department d) => new()
    {
        DepartmentId = d.DepartmentId,
        Code = d.Code,
        Name = d.Name,
        Description = d.Description,
        CourseCount = d.CourseCount,
        TotalCredits = d.TotalCredits
    };
}
