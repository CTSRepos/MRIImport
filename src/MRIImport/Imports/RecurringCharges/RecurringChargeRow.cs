using MRIImport.Shared;

namespace MRIImport.Imports.RecurringCharges;

/// <summary>One row of the recurring charges file. Properties match the MRI CMRECC columns one for one.</summary>
public sealed class RecurringChargeRow : ImportRow
{
    // PK fields
    public string? BLDGID     { get; set; }
    public string? LEASID     { get; set; }
    public string? INCCAT     { get; set; }
    public string? EFFDATE    { get; set; }

    // Required NOT NULL fields
    public string? FRQUENCY   { get; set; }
    public string? MFEXEMPT   { get; set; }
    public string? CHARGEDAY  { get; set; }
    public string? ADVANCE    { get; set; }
    public string? INEFFECT   { get; set; }
    public string? PROPOSED   { get; set; }

    // Optional fields
    public string? AMOUNT     { get; set; }
    public string? BEGMONTH   { get; set; }
    public string? CATUSAGE   { get; set; }
    public string? LASTBILL   { get; set; }
    public string? ADDRID     { get; set; }
    public string? BYSQFT     { get; set; }
    public string? SQFTTYPE   { get; set; }
    public string? LASTDATE   { get; set; }
    public string? USERID     { get; set; }
    public string? ENDDATE    { get; set; }
    public string? MEMOICAT   { get; set; }
    public string? RTAXGRPID  { get; set; }
    public string? AUTOJE     { get; set; }
    public string? CURRCODE   { get; set; }
    public string? DEPARTMENT { get; set; }
    public string? ACHFLAG    { get; set; }
    public string? AUTOEXCEPTION  { get; set; }
    public string? REVIEWAGREED   { get; set; }
    public string? NOTE       { get; set; }
}
