namespace CampusPortal.Api.Models;

/// <summary>An academic department with the aggregate figures returned by usp_Department_GetAllWithStats.</summary>
public class Department
{
    public int DepartmentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Aggregates (LEFT JOIN Courses + GROUP BY)
    public int CourseCount { get; set; }
    public int TotalCredits { get; set; }
    public int TotalCapacity { get; set; }
}
