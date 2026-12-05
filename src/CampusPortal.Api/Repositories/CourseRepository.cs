using System.Data;
using CampusPortal.Api.DataAccess;
using CampusPortal.Api.Models;
using Microsoft.Data.SqlClient;

namespace CampusPortal.Api.Repositories;

/// <summary>
/// ADO.NET data access for courses.
/// Reads use SqlCommand + SqlDataReader (forward-only, read-only); writes call stored procedures
/// with typed SqlParameters, so user input is never concatenated into SQL (no SQL injection).
/// </summary>
public class CourseRepository : ICourseRepository
{
    private readonly ISqlConnectionFactory _factory;
    public CourseRepository(ISqlConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Course>> GetAllAsync(string? search = null, int? departmentId = null)
    {
        try
        {
            await using SqlConnection conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("dbo.usp_Course_GetAll", conn) { CommandType = CommandType.StoredProcedure };
            cmd.AddParam("@Search", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), 100);
            cmd.AddParam("@DepartmentId", SqlDbType.Int, departmentId);

            await conn.OpenAsync();
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
            var list = new List<Course>();
            while (await reader.ReadAsync())
                list.Add(Map(reader));
            return list;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "read courses"); }
    }

    public async Task<Course?> GetByIdAsync(int id)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("dbo.usp_Course_GetById", conn) { CommandType = CommandType.StoredProcedure };
            cmd.AddParam("@CourseId", SqlDbType.Int, id);

            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleRow);
            return await reader.ReadAsync() ? Map(reader) : null;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "read the course"); }
    }

    public async Task<bool> CodeExistsAsync(string courseCode, int? excludeCourseId = null)
    {
        // Parameterised inline query + ExecuteScalar
        const string sql = @"SELECT CASE WHEN EXISTS (
                                 SELECT 1 FROM dbo.Courses
                                 WHERE CourseCode = @CourseCode
                                   AND (@ExcludeId IS NULL OR CourseId <> @ExcludeId))
                             THEN 1 ELSE 0 END;";
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.AddParam("@CourseCode", SqlDbType.NVarChar, courseCode, 20);
            cmd.AddParam("@ExcludeId", SqlDbType.Int, excludeCourseId);

            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 1;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "check the course code"); }
    }

    public async Task<int> AddAsync(Course course)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("dbo.usp_Course_Insert", conn) { CommandType = CommandType.StoredProcedure };
            AddCourseParams(cmd, course);
            cmd.AddParam("@CreatedByUserId", SqlDbType.Int, course.CreatedByUserId);
            var newId = cmd.AddOutputParam("@NewCourseId", SqlDbType.Int);

            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
            return (int)newId.Value;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "create the course"); }
    }

    public async Task<bool> UpdateAsync(Course course)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("dbo.usp_Course_Update", conn) { CommandType = CommandType.StoredProcedure };
            cmd.AddParam("@CourseId", SqlDbType.Int, course.CourseId);
            AddCourseParams(cmd, course);

            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "update the course"); }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("dbo.usp_Course_Delete", conn) { CommandType = CommandType.StoredProcedure };
            cmd.AddParam("@CourseId", SqlDbType.Int, id);

            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "delete the course"); }
    }

    private static void AddCourseParams(SqlCommand cmd, Course c)
    {
        cmd.AddParam("@CourseCode", SqlDbType.NVarChar, c.CourseCode, 20);
        cmd.AddParam("@Title", SqlDbType.NVarChar, c.Title, 150);
        cmd.AddParam("@Description", SqlDbType.NVarChar, c.Description, 1000);
        cmd.AddParam("@Credits", SqlDbType.Int, c.Credits);
        cmd.AddParam("@Capacity", SqlDbType.Int, c.Capacity);
        cmd.AddParam("@InstructorName", SqlDbType.NVarChar, c.InstructorName, 100);
        cmd.AddParam("@StartDate", SqlDbType.Date, c.StartDate.ToDbDate());
        cmd.AddParam("@DepartmentId", SqlDbType.Int, c.DepartmentId);
    }

    /// <summary>Maps one SqlDataReader row (from vw_CourseDetails) to a Course.</summary>
    internal static Course Map(IDataRecord r) => new()
    {
        CourseId = r.GetInt32(r.GetOrdinal("CourseId")),
        CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
        Title = r.GetString(r.GetOrdinal("Title")),
        Description = r.GetNullableString("Description"),
        Credits = r.GetInt32(r.GetOrdinal("Credits")),
        Capacity = r.GetInt32(r.GetOrdinal("Capacity")),
        InstructorName = r.GetString(r.GetOrdinal("InstructorName")),
        StartDate = r.GetDateOnly("StartDate"),
        DepartmentId = r.GetInt32(r.GetOrdinal("DepartmentId")),
        CreatedByUserId = r.GetNullableInt("CreatedByUserId"),
        CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt")),
        UpdatedAt = r.GetNullableDateTime("UpdatedAt"),
        DepartmentCode = r.GetString(r.GetOrdinal("DepartmentCode")),
        DepartmentName = r.GetString(r.GetOrdinal("DepartmentName")),
        CreatedBy = r.GetNullableString("CreatedBy")
    };
}
