using Dapper;
using Microsoft.Extensions.Logging;
using MRIImport.Core.Models;

namespace MRIImport.Core.Data;

public sealed partial class MriDb
{
    /// <summary>
    /// Inserts journal rows in one transaction. Unless <paramref name="keepGlRefs"/> is set,
    /// each distinct REF in the file is given the next number from MRISEQ 'JOURNAL'.
    /// </summary>
    public async Task<(int RowCount, int EntryCount, string FirstRef)> UploadJournalAsync(
        List<MRIJournal> data, string userId, bool keepGlRefs)
    {
        LogUpload("JOURNAL", data.Count);

        var (cn, tx) = await BeginAsync();
        await using var _cn = cn;
        await using var _tx = tx;
        try
        {
            var mriseq = await GetLastUsedSeqAsync(cn, tx, "JOURNAL");
            var refLen = await GetFieldLengthAsync(cn, tx, "journal", "REF");

            var distinctRefs = data.Select(r => r.REF).Distinct().ToList();
            var firstRef = keepGlRefs
                ? (distinctRefs.FirstOrDefault() ?? string.Empty)
                : (mriseq + 1).ToString(System.Globalization.CultureInfo.InvariantCulture).PadRight(refLen, '0');

            var now = Now();
            var entryCount = 0;
            foreach (var originalRef in distinctRefs)
            {
                mriseq++;
                entryCount++;
                foreach (var row in data.Where(r => r.REF == originalRef))
                {
                    if (!keepGlRefs)
                        row.REF = mriseq.ToString(System.Globalization.CultureInfo.InvariantCulture).PadRight(refLen, '0');
                    row.USERID = userId;
                    row.LASTDATE = now;
                }
            }

            await cn.ExecuteAsync(BuildInsertSql<MRIJournal>(), data, tx);

            if (!keepGlRefs)
                await cn.ExecuteAsync("UPDATE MRISEQ SET LASTUSED = @x WHERE SEQID = 'JOURNAL'", new { x = mriseq }, tx);

            await tx.CommitAsync();
            LogCommitted("JOURNAL", data.Count);
            return (data.Count, entryCount, firstRef);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    [LoggerMessage(LogLevel.Information, "Uploading {Count} rows to {Table}")]
    private partial void LogUpload(string table, int count);

    [LoggerMessage(LogLevel.Information, "{Table} upload committed: {Count} rows")]
    private partial void LogCommitted(string table, int count);
}
