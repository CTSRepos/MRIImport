namespace MRIImport.Core.Models;

// Reference / lookup rows loaded from MRI (not from import files).
// Properties are nullable because Dapper maps database NULLs straight through.

public sealed class MRIEntity
{
    public string? ENTITYID { get; set; }
    public string? NAME { get; set; }
    public string? CURPED { get; set; }
    public string? MAXPD { get; set; }
}

public sealed class MRIGLAccount
{
    public string? ACCTNUM { get; set; }
    public string? ACCTNAME { get; set; }
    public string? ACTIVE { get; set; }
    public string? JCREQ { get; set; }
}

public sealed class MRIDepartment
{
    public string? DEPARTMENT { get; set; }
    public string? DESCRPN { get; set; }
}

public sealed class MRIBudgetType
{
    public string? BUDTYPE { get; set; }
    public string? DESCRPTN { get; set; }
}

public sealed class MRIBasis
{
    public string? BASIS { get; set; }
    public string? DESCRPTN { get; set; }
}

public sealed class MRIJob
{
    public string? JOBCODE { get; set; }
    public string? DESCRPTN { get; set; }
    public string? JACTIVE { get; set; }
}

public sealed class MRIBuilding
{
    public string? BLDGID { get; set; }
    public string? BLDGNAME { get; set; }
    public DateTime? BILLDATE { get; set; }
}

public sealed class MRIIncomeCategory
{
    public string? INCCAT { get; set; }
    public string? DESCRPTN { get; set; }
}

public sealed class MRILease
{
    public string? BLDGID { get; set; }
    public string? LEASID { get; set; }
    public string? OCCPNAME { get; set; }
    public string? MOCCPID { get; set; }
    public string? OCCPSTAT { get; set; }
}

public sealed class MRIRealTaxGroup
{
    public string? RTAXGRPID { get; set; }
    public string? DESCRPTN { get; set; }
}

public sealed class MRISqftType
{
    public string? SQFTTYPE { get; set; }
    public string? DESCRPTN { get; set; }
}
