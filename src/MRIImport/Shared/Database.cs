using System.Collections.Concurrent;
using System.Globalization;
using Dapper;
using Microsoft.Data.SqlClient;

namespace MRIImport.Shared;

/// <summary>
/// Opens connections to the MRI database named by the page's <c>db</c> query-string value,
/// plus a few helpers every import's SQL uses.
/// </summary>
public sealed class Database(IConfiguration configuration)
{
    public const string DefaultName = "DEFAULT";

    private static readonly ConcurrentDictionary<(Type, string), string> s_insertSql = new();

    /// <summary>
    /// The connection string for <paramref name="name"/>. Only databases listed under
    /// <c>ConnectionStrings</c> can be reached; an unknown or missing name falls back to DEFAULT.
    /// </summary>
    public string GetConnectionString(string? name) =>
        (name.IsBlank() ? null : configuration.GetConnectionString(name!))
        ?? configuration.GetConnectionString(DefaultName)
        ?? throw new InvalidOperationException(
            $"No connection string found for database '{name}' and no '{DefaultName}' connection string is configured.");

    public async Task<SqlConnection> OpenAsync(string? name)
    {
        var cn = new SqlConnection(GetConnectionString(name));
        await cn.OpenAsync();
        return cn;
    }

    /// <summary>Runs a query whose first column is a code and returns the distinct codes.</summary>
    public static async Task<HashSet<string>> QueryCodesAsync(SqlConnection cn, string sql) =>
        (await cn.QueryAsync<string?>(sql)).OfType<string>().ToHashSet(StringComparer.Ordinal);

    /// <summary>MRISEQ.LASTUSED for a sequence.</summary>
    public static Task<int> GetLastUsedSequenceAsync(SqlConnection cn, SqlTransaction tx, string seqId) =>
        cn.QueryFirstOrDefaultAsync<int>("SELECT lastused FROM mriseq WHERE seqid = @SeqId", new { SeqId = seqId }, tx);

    public static Task SetLastUsedSequenceAsync(SqlConnection cn, SqlTransaction tx, string seqId, int value) =>
        cn.ExecuteAsync("UPDATE MRISEQ SET LASTUSED = @Value WHERE SEQID = @SeqId", new { Value = value, SeqId = seqId }, tx);

    /// <summary>A column's length from MRI's data dictionary (MRIField).</summary>
    public static Task<int> GetFieldLengthAsync(SqlConnection cn, SqlTransaction tx, string table, string field) =>
        cn.QueryFirstOrDefaultAsync<int>(
            "SELECT FLDLENGTH FROM MRIField WHERE tablename = @Table AND FIELDNAME = @Field",
            new { Table = table, Field = field }, tx);

    /// <summary>A sequence number as an MRI ID, zero-padded on the left: 124 in 6 characters is <c>000124</c>.</summary>
    public static string FormatSequenceId(int sequence, int fieldLength) =>
        sequence.Invariant().PadLeft(fieldLength, '0');

    /// <summary>Server-local time in the format MRI stores in LASTDATE.</summary>
    public static string Timestamp() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>
    /// <c>INSERT INTO table (every column of T) VALUES (@Column, ...)</c>, for rows whose properties
    /// match the table's columns one for one. Cached.
    /// </summary>
    public static string InsertSql<T>(string table) where T : ImportRow =>
        s_insertSql.GetOrAdd((typeof(T), table), key =>
        {
            var names = ImportRow.ColumnsOf(key.Item1).Select(p => p.Name).ToList();
            return $"INSERT INTO {key.Item2} ({string.Join(", ", names)}) VALUES ({string.Join(", ", names.Select(n => "@" + n))})";
        });
}
