using CampusPortal.Api.Models;

namespace CampusPortal.Api.Repositories;

/*
 * Data Access Layer contracts. The ADO.NET implementations live next to this file;
 * services depend only on these interfaces, so unit tests replace them with Moq mocks
 * and never touch the real database.
 */

public interface ICourseRepository
{
    Task<IReadOnlyList<Course>> GetAllAsync(string? search = null, int? departmentId = null);
    Task<Course?> GetByIdAsync(int id);
    Task<bool> CodeExistsAsync(string courseCode, int? excludeCourseId = null);
    /// <summary>Inserts the course and returns its new identity value.</summary>
    Task<int> AddAsync(Course course);
    /// <summary>Returns false when no row with that id exists.</summary>
    Task<bool> UpdateAsync(Course course);
    /// <summary>Returns false when no row with that id exists.</summary>
    Task<bool> DeleteAsync(int id);
}

public interface IDepartmentRepository
{
    Task<IReadOnlyList<Department>> GetAllWithStatsAsync();
    Task<bool> ExistsAsync(int id);
}

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(int id);
    Task<bool> EmailExistsAsync(string email);
    /// <summary>Inserts the user and returns its new identity value.</summary>
    Task<int> AddAsync(User user);
    Task<int> CountByDesignationAsync(string designation);
}
