using Dapper;
using MRIImport.Core.Models;

namespace MRIImport.Core.Data;

public sealed partial class MriDb
{
    private const string BudgetMergeSql = """
        MERGE BUDGETS AS target
        USING (SELECT @ACCTNUM    ACCTNUM
                     ,@ENTITYID   ENTITYID
                     ,@DEPARTMENT DEPARTMENT
                     ,@BASIS      BASIS
                     ,@BUDTYPE    BUDTYPE
                     ,@PERIOD     PERIOD
                     ,@ACTIVITY   ACTIVITY
                     ,@LASTDATE   LASTDATE
                     ,@USERID     USERID
                     ,@LOCKED     LOCKED) AS src
           ON (    target.ACCTNUM    = src.ACCTNUM
               AND target.ENTITYID   = src.ENTITYID
               AND target.DEPARTMENT = src.DEPARTMENT
               AND target.BASIS      = src.BASIS
               AND target.BUDTYPE    = src.BUDTYPE
               AND target.PERIOD     = src.PERIOD)
        WHEN MATCHED THEN
            UPDATE SET ACTIVITY = src.ACTIVITY
                      ,LASTDATE = src.LASTDATE
                      ,USERID   = src.USERID
                      ,LOCKED   = src.LOCKED
        WHEN NOT MATCHED THEN
            INSERT (PERIOD, ENTITYID, DEPARTMENT, ACCTNUM, BASIS,
                    BUDTYPE, ACTIVITY, LASTDATE, USERID, LOCKED)
            VALUES (src.PERIOD, src.ENTITYID, src.DEPARTMENT, src.ACCTNUM, src.BASIS,
                    src.BUDTYPE, src.ACTIVITY, src.LASTDATE, src.USERID, src.LOCKED)
        OUTPUT $action;
        """;

    /// <summary>
    /// Writes budget rows in one transaction.
    /// <para>Insert mode: plain INSERT; the primary key rejects rows that already exist.</para>
    /// <para>Upsert mode: MERGE on the full primary key (ACCTNUM, ENTITYID, DEPARTMENT, BASIS,
    /// BUDTYPE, PERIOD); matched rows get ACTIVITY, LASTDATE, USERID and LOCKED updated.</para>
    /// </summary>
    public async Task<(int Inserted, int Updated)> UploadBudgetAsync(
        List<MRIBudget> data, string userId, bool updateExisting)
    {
        LogUpload("BUDGETS", data.Count);

        var now = Now();
        foreach (var row in data)
        {
            row.USERID = userId;
            row.LASTDATE = now;
        }

        var (cn, tx) = await BeginAsync();
        await using var _cn = cn;
        await using var _tx = tx;
        try
        {
            int inserted = 0, updated = 0;

            if (updateExisting)
            {
                foreach (var row in data)
                {
                    var action = await cn.QuerySingleAsync<string>(BudgetMergeSql, row, tx);
                    if (action == "INSERT") inserted++;
                    else updated++;
                }
            }
            else
            {
                await cn.ExecuteAsync(BuildInsertSql<MRIBudget>(), data, tx);
                inserted = data.Count;
            }

            await tx.CommitAsync();
            LogCommitted("BUDGETS", data.Count);
            return (inserted, updated);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
