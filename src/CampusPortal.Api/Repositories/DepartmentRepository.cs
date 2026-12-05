using System.Data;
using CampusPortal.Api.DataAccess;
using CampusPortal.Api.Models;
using Microsoft.Data.SqlClient;

namespace CampusPortal.Api.Repositories;

/// <summary>
/// ADO.NET data access for departments.
/// GetAllWithStatsAsync shows the DISCONNECTED model: SqlDataAdapter.Fill opens the connection,
/// copies the result into a DataSet/DataTable and closes it again; the rows are then read offline.
/// </summary>
public class DepartmentRepository : IDepartmentRepository
{
    private readonly ISqlConnectionFactory _factory;
    public DepartmentRepository(ISqlConnectionFactory factory) => _factory = factory;

    public Task<IReadOnlyList<Department>> GetAllWithStatsAsync()
    {
        try
        {
            using var conn = _factory.CreateConnection();
            using var cmd = new SqlCommand("dbo.usp_Department_GetAllWithStats", conn) { CommandType = CommandType.StoredProcedure };
            using var adapter = new SqlDataAdapter(cmd);

            var dataSet = new DataSet("CampusPortal");
            adapter.Fill(dataSet, "Departments");        // connection opened and closed by Fill()

            IReadOnlyList<Department> result = dataSet.Tables["Departments"]!.AsEnumerable()
                .Select(row => new Department
                {
                    DepartmentId = row.Field<int>("DepartmentId"),
                    Code = row.Field<string>("Code")!,
                    Name = row.Field<string>("Name")!,
                    Description = row.Field<string?>("Description"),
                    CourseCount = row.Field<int>("CourseCount"),
                    TotalCredits = row.Field<int>("TotalCredits"),
                    TotalCapacity = row.Field<int>("TotalCapacity")
                })
                .ToList();
            return Task.FromResult(result);
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "read departments"); }
    }

    public async Task<bool> ExistsAsync(int id)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.Departments WHERE DepartmentId = @DepartmentId;";
        try
        {
            await using var conn = _factory.CreateConnection();
            await using var cmd = new SqlCommand(sql, conn);
            cmd.AddParam("@DepartmentId", SqlDbType.Int, id);
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }
        catch (SqlException ex) { throw DataAccessException.From(ex, "check the department"); }
    }
}
