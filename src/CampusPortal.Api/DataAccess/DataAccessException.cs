using Microsoft.Data.SqlClient;

namespace CampusPortal.Api.DataAccess;

/// <summary>
/// Raised by the Data Access Layer when SQL Server reports an error. It wraps the original
/// <see cref="SqlException"/> and keeps its error number, so the service layer can react
/// (duplicate key, foreign key, timeout) without depending on SqlClient. It also lets unit
/// tests simulate SqlException scenarios with Moq, because SqlException has no public constructor.
/// </summary>
public class DataAccessException : Exception
{
    public const int UniqueConstraintViolation = 2627;
    public const int UniqueIndexViolation = 2601;
    public const int ForeignKeyViolation = 547;   // also raised by CHECK constraints
    public const int Timeout = -2;

    public int SqlErrorNumber { get; }

    public DataAccessException(string message, int sqlErrorNumber, Exception? inner = null)
        : base(message, inner) => SqlErrorNumber = sqlErrorNumber;

    public bool IsDuplicateKey => SqlErrorNumber is UniqueConstraintViolation or UniqueIndexViolation;
    public bool IsConstraintViolation => SqlErrorNumber == ForeignKeyViolation;

    public static DataAccessException From(SqlException ex, string operation) =>
        new($"Database error while trying to {operation}.", ex.Number, ex);
}
