using MRIImport.Shared;

namespace MRIImport.Imports.Budget;

/// <summary>One row of the budget file. Properties match the MRI BUDGETS columns one for one.</summary>
public sealed class BudgetRow : ImportRow
{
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
