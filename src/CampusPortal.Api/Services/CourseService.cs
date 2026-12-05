using CampusPortal.Api.DataAccess;
using CampusPortal.Api.DTOs;
using CampusPortal.Api.Exceptions;
using CampusPortal.Api.Models;
using CampusPortal.Api.Repositories;

namespace CampusPortal.Api.Services;

public interface ICourseService
{
    Task<IReadOnlyList<CourseDto>> GetAllAsync(string? search = null, int? departmentId = null);
    Task<CourseDto> GetByIdAsync(int id);
    Task<CourseDto> CreateAsync(CourseRequest request, int? createdByUserId);
    Task<CourseDto> UpdateAsync(int id, CourseRequest request);
    Task DeleteAsync(int id);
}

/// <summary>
/// Business logic for course records: validation, duplicate checks, mapping, and turning
/// database errors (SqlException, wrapped in DataAccessException by the DAL) into clear API errors.
/// </summary>
public class CourseService : ICourseService
{
    private readonly ICourseRepository _courses;
    private readonly IDepartmentRepository _departments;

    public CourseService(ICourseRepository courses, IDepartmentRepository departments)
    {
        _courses = courses;
        _departments = departments;
    }

    public async Task<IReadOnlyList<CourseDto>> GetAllAsync(string? search = null, int? departmentId = null)
    {
        if (departmentId is <= 0)
            throw new BadRequestException("Department id must be a positive number.");
        if (search is { Length: > 100 })
            throw new BadRequestException("Search text must be 100 characters or fewer.");

        var list = await _courses.GetAllAsync(search, departmentId);
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<CourseDto> GetByIdAsync(int id)
    {
        if (id <= 0) throw new BadRequestException("Course id must be a positive number.");
        var course = await _courses.GetByIdAsync(id) ?? throw new NotFoundException($"Course with id {id} was not found.");
        return course.ToDto();
    }

    public async Task<CourseDto> CreateAsync(CourseRequest request, int? createdByUserId)
    {
        ArgumentNullException.ThrowIfNull(request);
        var code = NormaliseCode(request.CourseCode);
        await ValidateAsync(request, code, excludeId: null);

        var course = BuildCourse(request, code);
        course.CreatedByUserId = createdByUserId;

        int newId;
        try
        {
            newId = await _courses.AddAsync(course);
        }
        catch (DataAccessException ex) when (ex.IsDuplicateKey)
        {
            throw new ConflictException($"A course with code '{code}' already exists.");
        }
        catch (DataAccessException ex) when (ex.IsConstraintViolation)
        {
            throw new BadRequestException("The course breaks a database rule (check the department, credits and capacity).");
        }

        var saved = await _courses.GetByIdAsync(newId)
                    ?? throw new InvalidOperationException("The new course could not be read back from the database.");
        return saved.ToDto();
    }

    public async Task<CourseDto> UpdateAsync(int id, CourseRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (id <= 0) throw new BadRequestException("Course id must be a positive number.");

        _ = await _courses.GetByIdAsync(id) ?? throw new NotFoundException($"Course with id {id} was not found.");
        var code = NormaliseCode(request.CourseCode);
        await ValidateAsync(request, code, excludeId: id);

        var course = BuildCourse(request, code);
        course.CourseId = id;

        bool updated;
        try
        {
            updated = await _courses.UpdateAsync(course);
        }
        catch (DataAccessException ex) when (ex.IsDuplicateKey)
        {
            throw new ConflictException($"A course with code '{code}' already exists.");
        }
        catch (DataAccessException ex) when (ex.IsConstraintViolation)
        {
            throw new BadRequestException("The course breaks a database rule (check the department, credits and capacity).");
        }

        if (!updated) throw new NotFoundException($"Course with id {id} was not found.");
        var saved = await _courses.GetByIdAsync(id) ?? throw new NotFoundException($"Course with id {id} was not found.");
        return saved.ToDto();
    }

    public async Task DeleteAsync(int id)
    {
        if (id <= 0) throw new BadRequestException("Course id must be a positive number.");
        if (!await _courses.DeleteAsync(id))
            throw new NotFoundException($"Course with id {id} was not found.");
    }

    private async Task ValidateAsync(CourseRequest request, string code, int? excludeId)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new BadRequestException("Course code is required.");
        if (string.IsNullOrWhiteSpace(request.Title)) throw new BadRequestException("Title is required.");
        if (string.IsNullOrWhiteSpace(request.InstructorName)) throw new BadRequestException("Instructor name is required.");
        if (request.Credits is < 1 or > 10) throw new BadRequestException("Credits must be between 1 and 10.");
        if (request.Capacity is < 1 or > 500) throw new BadRequestException("Capacity must be between 1 and 500.");
        if (request.StartDate is null) throw new BadRequestException("Start date is required.");

        if (!await _departments.ExistsAsync(request.DepartmentId))
            throw new BadRequestException($"Department with id {request.DepartmentId} does not exist.");

        if (await _courses.CodeExistsAsync(code, excludeId))
            throw new ConflictException($"A course with code '{code}' already exists.");
    }

    private static Course BuildCourse(CourseRequest request, string code) => new()
    {
        CourseCode = code,
        Title = request.Title.Trim(),
        Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
        Credits = request.Credits,
        Capacity = request.Capacity,
        InstructorName = request.InstructorName.Trim(),
        StartDate = request.StartDate!.Value,
        DepartmentId = request.DepartmentId
    };

    private static string NormaliseCode(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();
}
