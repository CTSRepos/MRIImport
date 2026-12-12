# MRIImport

A .NET 10 Blazor Web App (Interactive Server) for importing XLSX / CSV files into MRI Software's SQL Server database.
UI built with [MudBlazor](https://mudblazor.com), data access with Dapper, logging with Serilog.
Designed to run embedded inside an MRI iframe: no navigation chrome, no authentication layer.

---

## Solution structure

```
MRIImport.slnx
├── global.json                  Pins the .NET 10 SDK; opts dotnet test into Microsoft.Testing.Platform
├── Directory.Build.props        Shared settings: net10.0, nullable, analyzers, warnings as errors
├── Directory.Packages.props     Central package management: every NuGet version lives here
├── .editorconfig
│
├── src/
│   ├── MRIImport.Core           Class library: all business logic, UI-agnostic
│   │   ├── Abstractions/        IImportHandler, IMRITable
│   │   ├── Common/              ImportContext, ImportResult/ImportError, ImportOptions, helpers
│   │   ├── Files/               ImportFileReader (XLSX/CSV → rows), ImportFileStore (audit copy)
│   │   ├── Data/                MriDb (Dapper; one partial file per import), factory, connection resolver
│   │   ├── Models/              One row model per MRI table + reference/lookup models
│   │   ├── Handlers/            ImportHandlerBase (shared pipeline) + one handler per import
│   │   └── ServiceCollectionExtensions.cs   AddMriImportCore(): registers everything
│   │
│   └── MRIImport.Web            Blazor Web App: presentation only
│       ├── Program.cs
│       ├── Components/
│       │   ├── App.razor, Routes.razor
│       │   ├── Layout/MainLayout.razor        Frameless layout + theme
│       │   ├── Shared/ImportPage.razor        File drop zone, Import button, result
│       │   ├── Shared/ImportResultView.razor  Success / validation-error grid / failure
│       │   ├── Shared/InfoDialog.razor
│       │   └── Pages/                         Journal, Budget, CmMisc, CmRecc, Home, NotFound, Error
│       └── wwwroot/templates/                 Excel templates offered for download (see below)
│
└── tests/
    └── MRIImport.Core.Tests     xUnit v3: file reader, SQL builder, every handler's validation rules
```

### The import pipeline

Every handler derives from `ImportHandlerBase<TRow, TReference>`, which runs the same steps:

1. **Check page inputs** (e.g. CMMisc batch date and description)
2. **Parse** the file into `TRow` objects (`ImportFileReader`)
3. **Normalise** each row (trim, upper-case, pad)
4. **Load reference data** from MRI (entities, accounts, buildings, ...) into hash lookups
5. **Validate**: a pure function of the rows and the reference data, so it is unit-tested without a database
6. **Upload** in a single transaction and return the success message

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

The "Download template" button appears only when the template file exists in
`src/MRIImport.Web/wwwroot/templates/`. Expected names:
`JOURNAL_UPLOAD_TEMPLATE.xlsx`, `BUDGET_UPLOAD_TEMPLATE.xlsx`, `CMMISC_UPLOAD_TEMPLATE.xlsx`, `CMRECC_UPLOAD_TEMPLATE.xlsx`.

---

## Adding a new import type

1. **Model**: `src/MRIImport.Core/Models/MyThing.cs`, a class deriving from `MRITableBase`
2. **Upload**: `src/MRIImport.Core/Data/MriDb.MyThing.cs`, a partial `MriDb` method that writes the rows
3. **Handler**: `src/MRIImport.Core/Handlers/MyThingHandler.cs`, deriving from `ImportHandlerBase<MyThing, MyThingReferenceData>`
4. **Register** it in `ServiceCollectionExtensions.AddMriImportCore`
5. **Page**: `src/MRIImport.Web/Components/Pages/MyThing.razor`, which injects the handler and renders
   `<ImportPage Handler="Handler" />` (put any extra inputs inside it, and pass `GetExtraParameters`)
6. **Tests**: add validation tests to `tests/MRIImport.Core.Tests`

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

Requires the .NET 10 SDK (Visual Studio 2026, Rider, or VS Code with C# Dev Kit).

```bash
dotnet build
```

```bash
dotnet test
```

```bash
dotnet run --project src/MRIImport.Web
```

The launch profile opens `https://localhost:7180/journal?db=MRI_TEST&UserId=devuser`.

---

## IIS deployment

1. Install the **ASP.NET Core 10.0 Hosting Bundle** on the server
2. Publish: `dotnet publish src/MRIImport.Web -c Release -o publish`
3. Point an IIS application at the publish output; app pool = **No Managed Code**
4. Enable **WebSockets** in IIS (Blazor Server uses them; it falls back to long polling otherwise)
5. Make sure the app pool identity can write to `ApplicationSettings:FileSavePath`

Iframe embedding: the app suppresses the `X-Frame-Options` header that ASP.NET Core antiforgery
would otherwise add, so MRI can frame it from another origin.

---

## Known issues carried over from the original code

These behave exactly as before the .NET 10 migration and are flagged for review:

- **Journal REF numbers use `PadRight`** (`MriDb.Journal.cs`): the next sequence number is padded with
  zeros on the *right* to the REF field length (sequence 124 with length 6 gives `124000`). CMMisc batch IDs
  had the same defect and now pad on the left (`000124`); if MRI expects left-padded journal REFs too,
  switch the journal code to `MriDb.FormatSequenceId`.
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
