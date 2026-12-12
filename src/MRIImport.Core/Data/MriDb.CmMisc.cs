using Dapper;
using MRIImport.Core.Models;

namespace MRIImport.Core.Data;

public sealed partial class MriDb
{
    /// <summary>
    /// Formats a sequence number as an MRI ID: zero-padded on the left to the field length
    /// (sequence 124 in a 6-character field gives <c>000124</c>).
    /// </summary>
    internal static string FormatSequenceId(int sequence, int fieldLength) =>
        sequence.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(fieldLength, '0');

    /// <summary>
    /// Creates a CMBTCH batch header (numbered from MRISEQ 'CMBATCH') and inserts the
    /// CMMISC rows into it, all in one transaction. Returns the new batch ID.
    /// </summary>
    public async Task<string> UploadCmMiscAsync(
        List<MRICMMisc> data, string batchDate, string description)
    {
        LogUpload("CMMISC", data.Count);

        var (cn, tx) = await BeginAsync();
        await using var _cn = cn;
        await using var _tx = tx;
        try
        {
            var mriseq = await GetLastUsedSeqAsync(cn, tx, "CMBATCH");
            var batchIdLen = await GetFieldLengthAsync(cn, tx, "CMBTCH", "CMBATCHID");

            var nextSeq = mriseq + 1;
            var batchId = FormatSequenceId(nextSeq, batchIdLen);

            await cn.ExecuteAsync("""
                INSERT INTO CMBTCH (CMBATCHID, TYPE, STATUS, BATCHDATE, DESCRPTN, CONTENT, INPROGRESS, JOBCOST)
                VALUES (@P1, @P2, @P3, @P4, @P5, @P6, @P7, @P8)
                """,
                new { P1 = batchId, P2 = "N", P3 = "O", P4 = batchDate, P5 = description, P6 = "N", P7 = "N", P8 = "N" },
                tx);

            await cn.ExecuteAsync(
                "UPDATE MRISEQ SET LASTUSED = @P1 WHERE SEQID = 'CMBATCH'",
                new { P1 = nextSeq }, tx);

            await cn.ExecuteAsync("""
                INSERT INTO CMMISC
                    (CMBATCHID, ITEM, BLDGID, LEASID, TRANDATE, INCCAT,
                     SRCCODE,   DESCRPTN, TRANAMT, DEPARTMENT, POSTORDER)
                VALUES
                    (@CMBATCHID, @ITEM, @BLDGID, @LEASID, @TRANDATE, @INCCAT,
                     @SRCCODE,  @DESCRPTN, @TRANAMT, '@', @ITEM)
                """,
                data.Select(row => new
                {
                    CMBATCHID = batchId,
                    row.ITEM,
                    row.BLDGID,
                    row.LEASID,
                    row.TRANDATE,
                    row.INCCAT,
                    row.SRCCODE,
                    row.DESCRPTN,
                    row.TRANAMT
                }),
                tx);

            await tx.CommitAsync();
            LogCommitted("CMMISC", data.Count);
            return batchId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}
