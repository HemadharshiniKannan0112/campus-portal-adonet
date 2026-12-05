using System.Data;
using Microsoft.Data.SqlClient;

namespace CampusPortal.Api.DataAccess;

/// <summary>Small helpers that keep ADO.NET code short: typed parameters and null-safe reads.</summary>
public static class SqlHelpers
{
    /// <summary>Adds a typed parameter. A null value is sent as DBNull.Value.</summary>
    public static SqlParameter AddParam(this SqlCommand cmd, string name, SqlDbType type, object? value, int size = 0)
    {
        var p = size > 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
        return p;
    }

    public static SqlParameter AddOutputParam(this SqlCommand cmd, string name, SqlDbType type)
    {
        var p = new SqlParameter(name, type) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(p);
        return p;
    }

    public static string? GetNullableString(this IDataRecord r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    public static int? GetNullableInt(this IDataRecord r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetInt32(i);
    }

    public static DateTime? GetNullableDateTime(this IDataRecord r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetDateTime(i);
    }

    /// <summary>SQL DATE columns come back as DateTime; the API uses DateOnly.</summary>
    public static DateOnly GetDateOnly(this IDataRecord r, string column) =>
        DateOnly.FromDateTime(r.GetDateTime(r.GetOrdinal(column)));

    public static object ToDbDate(this DateOnly date) => date.ToDateTime(TimeOnly.MinValue);
}
