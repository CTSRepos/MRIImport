using MRIImport.Shared;

namespace MRIImport.Imports.TenantCharges;

/// <summary>One row of the tenant charges file (written to CMMISC).</summary>
public sealed class TenantChargeRow : ImportRow
{
    public string? ITEM { get; set; }
    public string? BLDGID { get; set; }
    public string? LEASID { get; set; }
    public string? TRANDATE { get; set; }
    public string? INCCAT { get; set; }
    public string? SRCCODE { get; set; }
    public string? DESCRPTN { get; set; }
    public string? TRANAMT { get; set; }
}
