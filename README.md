# MinistryLab Workshop — Day 4

Bilingual budget and expenditure application with ASP.NET Core Identity and SQL Server. Local Development remains configured for the local Day 4 SQL Express database; Azure deployment uses a separate App Service setting and managed identity.

## Run locally

Open MinistryLab.Day4.slnx in Visual Studio 2026 with the ASP.NET workload and .NET 10 SDK. Press F5 to launch http://localhost:5489, then sign in using the administrator or a provisioned account. Change the interface language in the header.

The trainer machine already has the Day 4 database and local settings. Changes persist across restarts.

## Fresh checkout on another machine

1. Create an empty `MInistryLab_Day4_DB` on the local SQL Server Express instance (`localhost\\SQLEXPRESS`). Run `Workshop/Database/CreateMinistryLabBudget.sql` once in SSMS against that empty database. It creates the schema and initial fictional examples. It does not reproduce subsequent classroom transactions. Skip this step if the database has already been restored or migrated.
2. The Development connection string is in the ignored `Workshop/appsettings.Development.json` file and targets `MInistryLab_Day4_DB` using Windows integrated security. Keep machine-specific connection settings and credentials out of source control.
3. Start the application and open /api/departments and /api/budgets?fiscalYear=2026 in the same browser to inspect the JSON responses.

## Project map

- Components and Localization contain the Blazor Interactive Server interface and English/Arabic text.
- Models contains the data passed between the UI and ledger.
- Data/BudgetDbContext.cs and BudgetEntities.cs map the SQL tables and balance view using EF Core.
- Services/EfCoreLedger.cs handles requests, decisions, payments and transfers. Program.cs selects it through ILedger. The earlier in-memory implementation remains available for comparison.
- Services/BudgetApi.cs defines the read-only department and budget endpoints. Services/SummaryExport.cs produces the CSV report.
- Database contains the initial schema and seed script. The conceptual diagram is in Workshop/database-design-concept.svg.

## Azure App Service deployment

See [Workshop/Database/IdentitySetup.md](Workshop/Database/IdentitySetup.md) for Azure SQL `MinistryLabDB`, Managed Identity, network, schema migration, and permission requirements. The manual GitHub Actions workflow is `.github/workflows/deploy-app-service.yml`; configure its OIDC repository variables and Azure federated credential before running it. Azure connection settings are supplied by App Service and do not replace the ignored local `Workshop/appsettings.Development.json`.
