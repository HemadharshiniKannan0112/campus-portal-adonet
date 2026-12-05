using System.ComponentModel.DataAnnotations;

namespace CampusPortal.Api.DTOs;

/// <summary>Course as returned to the client (joined with its department and creator).</summary>
public class CourseDto
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Credits { get; set; }
    public int Capacity { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>Payload used by Teachers to create or update a course.</summary>
public class CourseRequest
{
    [Required(ErrorMessage = "Course code is required.")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "Course code must be 3 to 20 characters.")]
    [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "Course code may contain only letters, digits and hyphens.")]
    public string CourseCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Title must be 3 to 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(1, 10, ErrorMessage = "Credits must be between 1 and 10.")]
    public int Credits { get; set; }

    [Range(1, 500, ErrorMessage = "Capacity must be between 1 and 500.")]
    public int Capacity { get; set; }

    [Required(ErrorMessage = "Instructor name is required.")]
    [StringLength(100)]
    public string InstructorName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start date is required.")]
    public DateOnly? StartDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a department.")]
    public int DepartmentId { get; set; }
}

public class DepartmentDto
{
    public int DepartmentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CourseCount { get; set; }
    public int TotalCredits { get; set; }
}

public class DashboardStatsDto
{
    public int TotalCourses { get; set; }
    public int TotalDepartments { get; set; }
    public int TotalCapacity { get; set; }
    public int TotalTeachers { get; set; }
    public int TotalStudents { get; set; }
    public IReadOnlyList<DepartmentDto> Departments { get; set; } = Array.Empty<DepartmentDto>();
    public IReadOnlyList<CourseDto> UpcomingCourses { get; set; } = Array.Empty<CourseDto>();
}
