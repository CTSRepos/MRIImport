namespace MRIImport.Core.Models;

/// <summary>A row of the CMMISC (miscellaneous tenant charge) import.</summary>
public sealed class MRICMMisc : MRITableBase
{
    public override string TableName => "CMMISC";

    public string? CMBATCHI { get; set; }
    public string? ITEM { get; set; }
    public string? BLDGID { get; set; }
    public string? LEASID { get; set; }
    public string? TRANDATE { get; set; }
    public string? INCCAT { get; set; }
    public string? SRCCODE { get; set; }
    public string? DESCRPTN { get; set; }
    public string? TRANAMT { get; set; }
    public string? REFNMBR { get; set; }
}
