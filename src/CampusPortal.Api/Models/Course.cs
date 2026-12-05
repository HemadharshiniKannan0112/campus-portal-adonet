namespace CampusPortal.Api.Models;

/// <summary>
/// A course record. Plain C# class (POCO): it is filled by the ADO.NET Data Access Layer
/// from a SqlDataReader row of dbo.vw_CourseDetails, so it also carries the joined
/// department and creator columns.
/// </summary>
public class Course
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
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Joined columns (INNER JOIN Departments, LEFT JOIN Users)
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string? CreatedBy { get; set; }
}
