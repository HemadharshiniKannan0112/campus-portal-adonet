namespace CampusPortal.Api.Models;

/// <summary>
/// Role names. They match the values allowed by CK_Users_Designation in the database
/// and are used in JWT claims and [Authorize(Roles = ...)] attributes.
/// Student = read only, Teacher = full CRUD.
/// </summary>
public static class Roles
{
    public const string Student = "Student";
    public const string Teacher = "Teacher";

    public static readonly string[] All = { Student, Teacher };

    /// <summary>Returns the canonical role name ("Student"/"Teacher") or null if not valid.</summary>
    public static string? Normalise(string? value) =>
        All.FirstOrDefault(r => string.Equals(r, value?.Trim(), StringComparison.OrdinalIgnoreCase));
}
