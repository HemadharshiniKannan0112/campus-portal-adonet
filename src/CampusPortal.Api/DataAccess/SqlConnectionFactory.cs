using Microsoft.Data.SqlClient;

namespace CampusPortal.Api.DataAccess;

/// <summary>Creates SqlConnection objects from the connection string in appsettings.json.</summary>
public interface ISqlConnectionFactory
{
    SqlConnection CreateConnection();
}

public class SqlConnectionFactory : ISqlConnectionFactory
{
    public const string ConnectionStringName = "CampusPortalDb";
    private readonly string _connectionString;

    /// <summary>The connection string is injected through IConfiguration (ConnectionStrings:CampusPortalDb).</summary>
    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing from appsettings.json.");
    }

    // Each call returns a new, closed connection. Callers open it inside a 'using' block,
    // and ADO.NET connection pooling re-uses the physical connection behind the scenes.
    public SqlConnection CreateConnection() => new(_connectionString);
}
