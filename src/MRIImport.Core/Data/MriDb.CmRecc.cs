using Dapper;
using MRIImport.Core.Models;

namespace MRIImport.Core.Data;

public sealed partial class MriDb
{
    private const string EndOverlappingCmReccSql = """
        UPDATE CMRECC
        SET    ENDDATE  = DATEADD(day, -1, @EFFDATE)
              ,LASTDATE = @LASTDATE
              ,USERID   = @USERID
        WHERE  BLDGID  = @BLDGID
        AND    LEASID  = @LEASID
        AND    INCCAT  = @INCCAT
        AND    EFFDATE <= @EFFDATE
        AND    (ENDDATE IS NULL OR ENDDATE >= @EFFDATE)
        """;

    /// <summary>
    /// In one transaction: ends every active CMRECC charge that overlaps an incoming row
    /// (same BLDGID, LEASID and INCCAT; ENDDATE set to EFFDATE - 1 day), then inserts the new rows.
    /// </summary>
    public async Task<(int Inserted, int Ended)> UploadCmReccAsync(List<MRICmRecc> data, string userId)
    {
        LogUpload("CMRECC", data.Count);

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
            var ended = 0;
            foreach (var row in data)
            {
                ended += await cn.ExecuteAsync(EndOverlappingCmReccSql, new
                {
                    row.EFFDATE,
                    row.BLDGID,
                    row.LEASID,
                    row.INCCAT,
                    LASTDATE = now,
                    USERID = userId
                }, tx);
            }

            await cn.ExecuteAsync(BuildInsertSql<MRICmRecc>(), data, tx);

            await tx.CommitAsync();
            LogCommitted("CMRECC", data.Count);
            return (data.Count, ended);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
