using System.Data;
using CampusPortal.Api.DataAccess;
using CampusPortal.Api.Models;
using Microsoft.Data.SqlClient;

namespace CampusPortal.Api.Repositories;

/// <summary>ADO.NET data access for user accounts (parameterised queries + a stored procedure for registration).</summary>
public class UserRepository : IUserRepository
{
    private const string SelectColumns =
        "SELECT UserId, FullName, DateOfBirth, Designation, Email, PasswordHash, CreatedAt FROM dbo.Users ";

    private readonly ISqlConnectionFactory _factory;
    public UserRepository(ISqlConnectionFactory factory) => _factory = factory;

    public Task<User?> GetByEmailAsync(string email) =>
        QuerySingleAsync(SelectColumns + "WHERE Email = @Email;",
            cmd => cmd.AddParam("@Email", SqlDbType.NVarChar, email, 150));

    public Task<User?> GetByIdAsync(int id) =>
        QuerySingleAsync(SelectColumns + "WHERE UserId = @UserId;",
            cmd => cmd.AddParam("@UserId", SqlDbType.Int, id));

    public async Task<bool> EmailExistsAsync(string email)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Users WHERE Email = @Email;", conn);
            cmd.AddParam("@Email", SqlDbType.NVarChar, email, 150);
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "check the email address"); }
    }

    public async Task<int> AddAsync(User user)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("dbo.usp_User_Register", conn) { CommandType = CommandType.StoredProcedure };
            cmd.AddParam("@FullName", SqlDbType.NVarChar, user.FullName, 100);
            cmd.AddParam("@DateOfBirth", SqlDbType.Date, user.DateOfBirth.ToDbDate());
            cmd.AddParam("@Designation", SqlDbType.NVarChar, user.Designation, 20);
            cmd.AddParam("@Email", SqlDbType.NVarChar, user.Email, 150);
            cmd.AddParam("@PasswordHash", SqlDbType.NVarChar, user.PasswordHash, 255);
            var newId = cmd.AddOutputParam("@NewUserId", SqlDbType.Int);

            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
            return (int)newId.Value;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "create the account"); }
    }

    public async Task<int> CountByDesignationAsync(string designation)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Users WHERE Designation = @Designation;", conn);
            cmd.AddParam("@Designation", SqlDbType.NVarChar, designation, 20);
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "count users"); }
    }

    private async Task<User?> QuerySingleAsync(string sql, Action<SqlCommand> addParameters)
    {
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            addParameters(cmd);
            await conn.OpenAsync();
            await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SingleRow);
            if (!await reader.ReadAsync()) return null;

            return new User
            {
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                DateOfBirth = reader.GetDateOnly("DateOfBirth"),
                Designation = reader.GetString(reader.GetOrdinal("Designation")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
            };
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "read the user"); }
    }
}
