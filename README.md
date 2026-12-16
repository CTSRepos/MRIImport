# MRIImport

A .NET 10 Blazor Web App for importing XLSX / CSV files into MRI Software's SQL Server database.
The pages run in the browser (Blazor WebAssembly) and call a small HTTP API on the server, so it
works behind a load balancer (WEB1 / WEB2) without WebSockets or sticky sessions.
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
├── src/MRIImport.Client/        The pages; they run in the browser (WebAssembly)
│   ├── Program.cs               MudBlazor + the HttpClient for the import API
│   ├── Routes.razor, Layout/, Pages/   Router, MainLayout (MRI theme), Home, NotFound
│   ├── Shared/
│   │   ├── ImportShell.razor        The common import page (see below)
│   │   ├── ImportResultPanel.razor  Success banner / validation-error grid / failure banner
│   │   ├── ImportApi.cs             Uploads the file to api/imports/{name}
│   │   └── ImportResult.cs          ImportResult, ImportError, ServerInfo (shared with the server)
│   └── Imports/                 One page per import
│       ├── Journal/JournalPage.razor
│       ├── Budget/BudgetPage.razor
│       ├── TenantCharges/TenantChargesPage.razor
│       └── RecurringCharges/RecurringChargesPage.razor
│
├── src/MRIImport/               The server: hosts the pages and runs the imports (deploy this one)
│   ├── Program.cs               Services: shared helpers + one line per import
│   ├── Components/              App.razor (HTML shell), Error page
│   ├── Shared/
│   │   ├── ImportEndpoints.cs       The API: api/info and api/imports/{name} (one line per import)
│   │   ├── ImportResult.cs          ImportRequest, ImportErrors, ImportFileException
│   │   ├── ImportRow.cs             Base for a spreadsheet row (just LineNumber)
│   │   ├── SpreadsheetReader.cs     XLSX/CSV → List<TRow>, columns matched by name
│   │   ├── Database.cs              Connection for ?db=, MRISEQ helpers, InsertSql<T>
│   │   ├── UploadStore.cs           Audit copy of every uploaded file
│   │   └── Text.cs                  IsBlank, IsDate, TrimUpper, ...
│   ├── Imports/                 One folder per import: the rows, validation and SQL
│   │   ├── Journal/             JournalRow.cs, JournalImport.cs
│   │   ├── Budget/              BudgetRow.cs, BudgetImport.cs
│   │   ├── TenantCharges/       TenantChargeRow.cs, TenantChargesImport.cs
│   │   └── RecurringCharges/    RecurringChargeRow.cs, RecurringChargesImport.cs
│   └── wwwroot/                 css, templates
│
└── tests/MRIImport.Tests/       One test file per import, plus reader, templates and API JSON
```

### An import folder

Each import is three files: the page in `MRIImport.Client/Imports/Xxx/`, and the row and
import classes in `MRIImport/Imports/Xxx/` (the page runs in the browser, the import on the server):

| File | Contains |
|---|---|
| `XxxPage.razor` | The route MRI calls, the help text, and any extra inputs (batch date, switches, ...) |
| `XxxRow.cs` | The spreadsheet columns, one `string?` property per column |
| `XxxImport.cs` | `RunAsync`, read top to bottom: read the file → normalise → load look-up lists → validate → save. All SQL for the import is in this file, for however many tables it writes, in one transaction. |

`Validate` is a pure function of the rows and the look-up lists, so it is unit-tested without a database.

### The common page

A page wraps its own inputs in `ImportShell`, names its server import and passes any extra values:

```razor
<ImportShell Title="Import Tenant Charges" Template="CMMISC_UPLOAD_TEMPLATE.xlsx"
             CanImport="_batchDate is not null"
             Import="cmmisc" Values="FormValues">
    <Help> ...instructions... </Help>
    <Fields> ...page-specific inputs... </Fields>
</ImportShell>
```

The shell provides the title, help dialog, template link, file drop zone, Import button and the
result banner. On Import it posts the file, `db`, `UserId` and the values to `api/imports/cmmisc`.
`ImportEndpoints` on the server saves the audit copy, runs the import and turns exceptions into
results: an unreadable file shows its message; a database error shows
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
- Blank rows are skipped: rows where every column the import reads is empty, spaces, invisible
  characters or an Excel error such as `#N/A` (lookup formulas copied below the data). Values in
  other columns, such as notes or totals, don't count. Errors refer to the row number in the file.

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
4. Copy the matching page under `src/MRIImport.Client/Imports/`; set the `@page` route, title,
   `Import="xxx"`, template name and help text.
5. Register the import in `Program.cs` (`builder.Services.AddTransient<XxxImport>();`) and add its
   line to the `switch` in `Shared/ImportEndpoints.cs`: `"xxx" => services.GetRequiredService<XxxImport>().RunAsync(request),`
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

1. Install the **ASP.NET Core 10.0 Hosting Bundle** on each server, then restart IIS
2. **Publish** (not just Build): `dotnet publish src/MRIImport -c Release -o C:\Publish\MRIImport`,
   or Visual Studio → Publish. The output must contain `wwwroot\_framework` (the browser app),
   `wwwroot\css`, `wwwroot\templates`, `runtimes` (SQL Server driver) and `web.config`.
   `bin\Release\...` is not deployable. Publish leaves out `BlazorDebugProxy` (Visual Studio
   debugging only) and translated resource folders (`cs`, `de`, ...): the app is English only.
3. Point an IIS application at the publish output; app pool = **No Managed Code**
4. Make sure the app pool identity can write to `ApplicationSettings:FileSavePath` and the `logs` folder
5. Put real connection strings in `appsettings.Production.json` on each server (publishing never overwrites it)

**Load balancing:** no WebSockets and no sticky sessions are needed. The pages run in the browser
and every server call is a standalone HTTP request, so WEB1 and WEB2 can each answer any of them.
The first visit downloads the browser app (a few MB, cached afterwards); "Loading…" shows meanwhile.

**Upload size:** `web.config` raises IIS's request limit to just over 50 MB to match `MaxUploadBytes`.
If you raise `MaxUploadBytes`, raise `maxAllowedContentLength` in `web.config` too.

The page footer shows the server and the build (`Build: <commit> (<time>)`) to confirm what each server runs.

The app works at the site root or in an IIS sub-application (e.g. `/MRIImport/`).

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
| Blazor WebAssembly 10 | Runs the pages in the browser |
| Dapper 2 | Lightweight SQL data access |
| ClosedXML 0.105 | XLSX file reading |
| Microsoft.Data.SqlClient 8 | SQL Server connectivity |
| Serilog.AspNetCore 10 | Structured logging to console and rolling file |
| xUnit v3 | Unit tests |
