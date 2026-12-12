using System.Collections.Concurrent;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using MRIImport.Core.Models;

namespace MRIImport.Core.Data;

/// <summary>
/// Dapper data access for one MRI database: reference lookups (this file) and one
/// upload method per import type (<c>MriDb.*.cs</c>). Every method opens its own connection.
/// </summary>
public sealed partial class MriDb
{
    private static readonly ConcurrentDictionary<Type, string> s_insertSql = new();

    private readonly string _connectionString;
    private readonly ILogger _logger;

    public MriDb(string connectionString, ILogger<MriDb> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    private SqlConnection NewConnection() => new(_connectionString);

    /// <summary>Server-local timestamp in the format MRI stores in LASTDATE.</summary>
    private static string Now() =>
        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    private async Task<List<T>> QueryListAsync<T>(string sql, CancellationToken ct)
    {
        await using var cn = NewConnection();
        return (await cn.QueryAsync<T>(new CommandDefinition(sql, cancellationToken: ct))).AsList();
    }

    private async Task<(SqlConnection, SqlTransaction)> BeginAsync()
    {
        var cn = NewConnection();
        await cn.OpenAsync();
        var tx = (SqlTransaction)await cn.BeginTransactionAsync();
        return (cn, tx);
    }

    // ── Reference / lookup queries ────────────────────────────────────────────

    public Task<List<MRIEntity>> GetEntityListAsync(CancellationToken ct = default) => QueryListAsync<MRIEntity>("""
        SELECT RTRIM(ENTITYID) ENTITYID
              ,RTRIM(NAME)     NAME
              ,CURPED
              ,dbo.udf_NewPeriod(curped, ISNULL(maxopen, 4)) MAXPD
        FROM   ENTITY (NOLOCK)
        ORDER  BY ENTITYID
        """, ct);

    public Task<List<MRIGLAccount>> GetAccountListAsync(CancellationToken ct = default) => QueryListAsync<MRIGLAccount>("""
        SELECT UPPER(RTRIM(ACCTNUM)) ACCTNUM
              ,RTRIM(ACCTNAME)       ACCTNAME
              ,ISNULL(ACTIVE,'Y')    ACTIVE
              ,ISNULL(JCREQ,'N')     JCREQ
        FROM   GACC (NOLOCK)
        WHERE  TYPE   IN ('B','C','I')
        AND    ACTIVE = 'Y'
        ORDER  BY ACCTNUM
        """, ct);

    public Task<List<MRIDepartment>> GetDepartmentListAsync(CancellationToken ct = default) => QueryListAsync<MRIDepartment>("""
        SELECT RTRIM(DEPARTMENT) DEPARTMENT
              ,RTRIM(DESCRPN)    DESCRPN
        FROM   GDEP
        ORDER  BY DEPARTMENT
        """, ct);

    public Task<List<MRIBudgetType>> GetBudgetTypeListAsync(CancellationToken ct = default) => QueryListAsync<MRIBudgetType>("""
        SELECT RTRIM(BUDTYPE)   BUDTYPE
              ,RTRIM(DESCRPTN) DESCRPTN
        FROM   GBTY (NOLOCK)
        ORDER  BY BUDTYPE
        """, ct);

    public Task<List<MRIBasis>> GetBasisListAsync(CancellationToken ct = default) => QueryListAsync<MRIBasis>("""
        SELECT RTRIM(BASIS)    BASIS
              ,RTRIM(DESCRPTN) DESCRPTN
        FROM   BTYP (NOLOCK)
        ORDER  BY BASIS
        """, ct);

    public Task<List<MRIJob>> GetJobListAsync(CancellationToken ct = default) => QueryListAsync<MRIJob>("""
        SELECT RTRIM(JOBCODE)      JOBCODE
              ,RTRIM(DESCRPTN)     DESCRPTN
              ,ISNULL(JACTIVE,'N') JACTIVE
        FROM   GJOB (NOLOCK)
        WHERE  JACTIVE = 'Y'
        ORDER  BY JOBCODE
        """, ct);

    public Task<List<MRIBuilding>> GetBuildingListAsync(CancellationToken ct = default) => QueryListAsync<MRIBuilding>("""
        SELECT RTRIM(BLDGID)   BLDGID
              ,RTRIM(BLDGNAME) BLDGNAME
              ,BILLDATE
        FROM   BLDG (NOLOCK)
        ORDER  BY BLDGID
        """, ct);

    public Task<List<MRIIncomeCategory>> GetIncomeCategoryListAsync(CancellationToken ct = default) => QueryListAsync<MRIIncomeCategory>("""
        SELECT RTRIM(INCCAT)   INCCAT
              ,RTRIM(DESCRPTN) DESCRPTN
        FROM   INCH (NOLOCK)
        ORDER  BY INCCAT
        """, ct);

    public Task<List<MRILease>> GetLeaseListAsync(CancellationToken ct = default) => QueryListAsync<MRILease>("""
        SELECT RTRIM(BLDGID)   BLDGID
              ,RTRIM(LEASID)   LEASID
              ,RTRIM(OCCPNAME) OCCPNAME
              ,RTRIM(MOCCPID)  MOCCPID
              ,RTRIM(OCCPSTAT) OCCPSTAT
        FROM   LEAS (NOLOCK)
        ORDER  BY BLDGID, LEASID
        """, ct);

    public Task<List<MRIRealTaxGroup>> GetRealTaxGroupListAsync(CancellationToken ct = default) => QueryListAsync<MRIRealTaxGroup>("""
        SELECT RTRIM(RTAXGRPID) RTAXGRPID
              ,RTRIM(DESCRPTN)  DESCRPTN
        FROM   RTAXGRP (NOLOCK)
        ORDER  BY RTAXGRPID
        """, ct);

    public Task<List<MRISqftType>> GetSqftTypeListAsync(CancellationToken ct = default) => QueryListAsync<MRISqftType>("""
        SELECT RTRIM(SQFTTYPE) SQFTTYPE
              ,RTRIM(DESCRPTN) DESCRPTN
        FROM   SQTY (NOLOCK)
        ORDER  BY SQFTTYPE
        """, ct);

    // ── Sequence helpers ──────────────────────────────────────────────────────

    private static Task<int> GetLastUsedSeqAsync(SqlConnection cn, SqlTransaction tx, string seqId) =>
        cn.QueryFirstOrDefaultAsync<int>(
            "SELECT lastused FROM mriseq WHERE seqid = @SeqId", new { SeqId = seqId }, tx);

    private static Task<int> GetFieldLengthAsync(SqlConnection cn, SqlTransaction tx, string tableName, string fieldName) =>
        cn.QueryFirstOrDefaultAsync<int>(
            "SELECT FLDLENGTH FROM MRIField WHERE tablename = @TableName AND FIELDNAME = @FieldName",
            new { TableName = tableName, FieldName = fieldName }, tx);

    /// <summary>
    /// Formats a sequence number as an MRI ID: zero-padded on the left to the field length
    /// (sequence 124 in a 6-character field gives <c>000124</c>).
    /// </summary>
    internal static string FormatSequenceId(int sequence, int fieldLength) =>
        sequence.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(fieldLength, '0');

    // ── SQL builder ───────────────────────────────────────────────────────────

    /// <summary>
    /// Parameterised INSERT for every data column of <typeparamref name="T"/>
    /// (<c>@PropertyName</c> parameters, matching Dapper's convention). Cached per type.
    /// </summary>
    internal static string BuildInsertSql<T>() where T : MRITableBase, new() =>
        s_insertSql.GetOrAdd(typeof(T), _ =>
        {
            var props = MRITableBase.GetDataProperties<T>();
            var columns = string.Join(", ", props.Select(p => p.Name));
            var parameters = string.Join(", ", props.Select(p => "@" + p.Name));
            return $"INSERT INTO {new T().TableName} ({columns}) VALUES ({parameters})";
        });
}
