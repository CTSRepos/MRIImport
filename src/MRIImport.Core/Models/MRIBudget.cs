namespace MRIImport.Core.Models;

/// <summary>A row of the BUDGETS import.</summary>
public sealed class MRIBudget : MRITableBase
{
    public override string TableName => "BUDGETS";

    public string? PERIOD { get; set; }
    public string? ENTITYID { get; set; }
    public string? DEPARTMENT { get; set; }
    public string? ACCTNUM { get; set; }
    public string? BASIS { get; set; }
    public string? BUDTYPE { get; set; }
    public string? ACTIVITY { get; set; }
    public string? LASTDATE { get; set; }
    public string? USERID { get; set; }
    public string? LOCKED { get; set; }
}
