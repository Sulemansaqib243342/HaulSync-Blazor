using System.Data;
using Microsoft.Data.SqlClient;

namespace HaulSync.Data;

/// <summary>Tiny ADO.NET helper: open a connection, run a command, read rows.</summary>
public class Db(IConfiguration cfg)
{
    private readonly string _cs = cfg.GetConnectionString("HaulSync")
        ?? throw new InvalidOperationException("Missing connection string 'HaulSync' in appsettings.json");

    public SqlConnection Open() { var c = new SqlConnection(_cs); c.Open(); return c; }

    public static SqlParameter P(string name, object? value) => new(name, value ?? DBNull.Value);

    /// <summary>SELECT many rows and map each one with the supplied function.</summary>
    public List<T> Query<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] ps)
    {
        using var con = Open(); using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddRange(ps);
        using var rd = cmd.ExecuteReader();
        var list = new List<T>();
        while (rd.Read()) list.Add(map(rd));
        return list;
    }

    public T? One<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] ps) where T : class
        => Query(sql, map, ps).FirstOrDefault();

    /// <summary>INSERT / UPDATE / DELETE. Returns the number of rows changed.</summary>
    public int Exec(string sql, params SqlParameter[] ps)
    {
        using var con = Open(); using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddRange(ps);
        return cmd.ExecuteNonQuery();
    }

    public object? Scalar(string sql, params SqlParameter[] ps)
    {
        using var con = Open(); using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddRange(ps);
        var v = cmd.ExecuteScalar();
        return v == DBNull.Value ? null : v;
    }

    /// <summary>Execute a SQL Server Stored Procedure (INSERT / UPDATE / DELETE).</summary>
    public int ExecProc(string procName, params SqlParameter[] ps)
    {
        using var con = Open(); using var cmd = new SqlCommand(procName, con) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddRange(ps);
        return cmd.ExecuteNonQuery();
    }

    /// <summary>Query rows from a SQL Server Stored Procedure.</summary>
    public List<T> QueryProc<T>(string procName, Func<SqlDataReader, T> map, params SqlParameter[] ps)
    {
        using var con = Open(); using var cmd = new SqlCommand(procName, con) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddRange(ps);
        using var rd = cmd.ExecuteReader();
        var list = new List<T>();
        while (rd.Read()) list.Add(map(rd));
        return list;
    }
}

/// <summary>Reader helpers so mapping code stays short and NULL-safe.</summary>
public static class Rd
{
    public static string S(this SqlDataReader r, string c) => r.IsDBNull(r.GetOrdinal(c)) ? "" : r.GetString(r.GetOrdinal(c));
    public static string? SN(this SqlDataReader r, string c) => r.IsDBNull(r.GetOrdinal(c)) ? null : r.GetString(r.GetOrdinal(c));
    public static Guid G(this SqlDataReader r, string c) => r.GetGuid(r.GetOrdinal(c));
    public static int I(this SqlDataReader r, string c) => r.GetInt32(r.GetOrdinal(c));
    public static double D(this SqlDataReader r, string c) => r.GetDouble(r.GetOrdinal(c));
    public static double? DN(this SqlDataReader r, string c) => r.IsDBNull(r.GetOrdinal(c)) ? null : r.GetDouble(r.GetOrdinal(c));
    public static decimal M(this SqlDataReader r, string c) => r.GetDecimal(r.GetOrdinal(c));
    public static bool B(this SqlDataReader r, string c) => r.GetBoolean(r.GetOrdinal(c));
    public static DateTime T(this SqlDataReader r, string c) => r.GetDateTime(r.GetOrdinal(c));
    public static DateTime? TN(this SqlDataReader r, string c) => r.IsDBNull(r.GetOrdinal(c)) ? null : r.GetDateTime(r.GetOrdinal(c));
}
