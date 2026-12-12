# MRIImport

A .NET 10 Blazor Web App (Interactive Server) for importing XLSX / CSV files into MRI Software's SQL Server database.
UI built with [MudBlazor](https://mudblazor.com), data access with Dapper, logging with Serilog.
Designed to run embedded inside an MRI iframe: no navigation chrome, no authentication layer.

---

## Solution structure

```
MRIImport.slnx
├── global.json                  Opts dotnet test into Microsoft.Testing.Platform (.NET 10 test runner)
├── Directory.Build.props        Shared settings: net10.0, nullable, analyzers, warnings as errors
├── Directory.Packages.props     Central package management: every NuGet version lives here
│
├── src/MRIImport/               The app (one project)
│   ├── Program.cs               Services: shared helpers + one line per import
│   ├── Components/              App shell: App, Routes, MainLayout, Home, NotFound, Error
│   │
│   ├── Shared/                  Small helpers every import uses
│   │   ├── ImportShell.razor        The common import page (see below)
│   │   ├── ImportResultPanel.razor  Success banner / validation-error grid / failure banner
│   │   ├── ImportResult.cs          ImportRequest, ImportResult, ImportError(s), ImportFileException
│   │   ├── ImportRow.cs             Base for a spreadsheet row (just LineNumber)
│   │   ├── SpreadsheetReader.cs     XLSX/CSV → List<TRow>, columns matched by name
│   │   ├── Database.cs              Connection for ?db=, MRISEQ helpers, InsertSql<T>
│   │   ├── UploadStore.cs           Audit copy of every uploaded file
│   │   └── Text.cs                  IsBlank, IsDate, TrimUpper, ...
│   │
│   └── Imports/                 One self-contained folder per import
│       ├── Journal/             JournalPage.razor, JournalRow.cs, JournalImport.cs
│       ├── Budget/              BudgetPage.razor, BudgetRow.cs, BudgetImport.cs
│       ├── TenantCharges/       TenantChargesPage.razor, TenantChargeRow.cs, TenantChargesImport.cs
│       └── RecurringCharges/    RecurringChargesPage.razor, RecurringChargeRow.cs, RecurringChargesImport.cs
│
└── tests/MRIImport.Tests/       One test file per import, plus reader and database helpers
```

### An import folder

Each import is three files and owns everything about that import:

| File | Contains |
|---|---|
| `XxxPage.razor` | The route MRI calls, the help text, and any extra inputs (batch date, switches, ...) |
| `XxxRow.cs` | The spreadsheet columns, one `string?` property per column |
| `XxxImport.cs` | `RunAsync`, read top to bottom: read the file → normalise → load look-up lists → validate → save. All SQL for the import is in this file, for however many tables it writes, in one transaction. |

`Validate` is a pure function of the rows and the look-up lists, so it is unit-tested without a database.

### The common page

A page wraps its own inputs in `ImportShell` and hands it the import to run:

```razor
<ImportShell Title="Import Tenant Charges" Template="CMMISC_UPLOAD_TEMPLATE.xlsx"
             CanImport="_batchDate is not null"
             OnImport="request => Import.RunAsync(request, _batchDate!.Value, _description!)">
    <Help> ...instructions... </Help>
    <Fields> ...page-specific inputs... </Fields>
</ImportShell>
```

The shell provides the title, help dialog, template link, file drop zone, Import button, the
audit copy of the upload, and the result banner. It also turns exceptions into banners:
an unreadable file shows its message; a database error shows
"The import failed with a database error. Nothing was saved." with the details underneath.

---

## How pages are called from MRI

```
https://yourserver/journal?db=BCP_PROD&UserId=jsmith
https://yourserver/budget?db=MRI_TEST&UserId=jsmith
https://yourserver/cmmisc?db=BCP_PROD&UserId=jsmith
https://yourserver/cmrecc?db=BCP_PROD&UserId=jsmith
```

- `db`: a named connection string in `appsettings.json` (unknown or missing falls back to `DEFAULT`)
- `UserId`: the MRI user performing the import (stamped on written rows)

The site root (`/`) lists the imports, which is handy for development and support.

---

## Import file requirements

- **XLSX**: must contain a worksheet named exactly `IMPORT`. Row 1 = column headers.
  Formula cells are read from the value Excel cached in the file; they are not recalculated.
- **CSV**: standard comma-separated. Row 1 = column headers.
- Column names must match the model's property names (case-insensitive). Extra columns are ignored.
- Completely empty rows are skipped. Errors refer to the row number in the file.

### Templates

Each import page has a "Download template" link in its tab bar. The templates live in
`src/MRIImport/wwwroot/templates/`:
`JOURNAL_UPLOAD_TEMPLATE.xlsx`, `BUDGET_UPLOAD_TEMPLATE.xlsx`, `CMMISC_UPLOAD_TEMPLATE.xlsx`, `CMRECC_UPLOAD_TEMPLATE.xlsx`.

Each has an **Instructions** sheet (steps, and every column with its rules) and an **IMPORT**
sheet with the column headers and sample rows. Required columns have blue headers. Edit them
in Excel as needed; `TemplateTests` checks that every IMPORT column is one the import knows
and that the sample rows read and validate. The link only shows if the file exists.

---

## Adding a new import type

1. Copy an existing folder under `src/MRIImport/Imports/` (e.g. `Budget`) and rename the files and classes.
2. In the row class, list the spreadsheet columns.
3. In the import class, write the look-ups, validation and SQL. Use `Database.InsertSql<TRow>("TABLE")`
   when the row's properties match a table's columns, or write the INSERT by hand.
4. In the page, set the `@page` route, title, template name and help text.
5. Register the import in `Program.cs`: `builder.Services.AddTransient<XxxImport>();`
6. Add validation tests in `tests/MRIImport.Tests`.

---

## Configuration (`appsettings.json`)

```json
{
  "ConnectionStrings": {
    "BCP_PROD": "Server=...;Database=BCP_PROD;...",
    "MRI_TEST": "Server=...;Database=MRI_TEST;...",
    "DEFAULT":  "Server=...;Database=MRI_TEST;..."
  },
  "ApplicationSettings": {
    "FileSavePath": "\\\\server\\Uploads\\",
    "MaxUploadBytes": 52428800
  }
}
```

The app refuses to start if `ApplicationSettings:FileSavePath` is missing.

Keep real passwords out of source control. For local development use
`dotnet user-secrets` or `appsettings.Development.json` (git-ignored); on the server use
environment variables (e.g. `ConnectionStrings__BCP_PROD`) or the IIS app's configuration.

---

## Local development

Requires the **.NET 10 SDK**: install Visual Studio 2026 (it includes it), or download the SDK from
<https://dotnet.microsoft.com/download/dotnet/10.0> for Rider or VS Code. Check with `dotnet --list-sdks`:
you need a line starting with `10.0.1` or higher (a `-preview` or `-rc` build is not enough).
Visual Studio 2022 cannot build .NET 10 projects.

```bash
dotnet build
```

```bash
dotnet test
```

```bash
dotnet run --project src/MRIImport
```

The launch profile opens `https://localhost:7180/journal?db=MRI_TEST&UserId=devuser`.

---

## IIS deployment

1. Install the **ASP.NET Core 10.0 Hosting Bundle** on the server
2. Publish: `dotnet publish src/MRIImport -c Release -o publish`
3. Point an IIS application at the publish output; app pool = **No Managed Code**
4. Enable **WebSockets** in IIS (Blazor Server uses them; it falls back to long polling otherwise)
5. Make sure the app pool identity can write to `ApplicationSettings:FileSavePath`

The app is published as `MRIImport.dll` (it was `MRIImport.Web.dll` before the projects were merged);
the `web.config` in the publish output already points at the new name.

Iframe embedding: the app suppresses the `X-Frame-Options` header that ASP.NET Core antiforgery
would otherwise add, so MRI can frame it from another origin.

---

## Known issues carried over from the original code

- **Dates and numbers are parsed with the server's culture.** Run the app with US regional settings,
  as MRI does, or `01/02/2024` may be read as 1 February.

---

## Dependencies

| Package | Purpose |
|---|---|
| MudBlazor 9 | UI component library |
| Dapper 2 | Lightweight SQL data access |
| ClosedXML 0.105 | XLSX file reading |
| Microsoft.Data.SqlClient 8 | SQL Server connectivity |
| Serilog.AspNetCore 10 | Structured logging to console and rolling file |
| xUnit v3 | Unit tests |
