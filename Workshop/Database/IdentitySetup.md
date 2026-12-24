# ASP.NET Core Identity and departmental access

## Initial administrator

In Development, the application bootstraps the initial administrator from the existing .NET user-secrets entries `Admin:username` and `Admin:password`. Keep those values in the user-secrets store; do not add them to source control, application settings, logs, or command-line arguments. The configured username is not printed, and the password is stored as an ASP.NET Identity hash. The administrator is created once and an existing account's password is not reset at startup. Passwords entered for other newly created accounts must meet the configured 12-character complexity policy.

Non-development environments do not read administrator secrets, create an administrator, or reset accounts. The existing Identity administrator account and its `Administrator` role must already be present in the deployed database.

## Database changes

In Development, `IdentityBootstrap` applies the additive `ApplicationIdentityDbContext` migration. In non-development environments it never runs EF migrations; the Identity schema must already be migrated before deployment. Startup ensures the application roles exist, so the application database principal needs permission to read and insert/update role rows, but it does not need schema-alteration rights from application startup. Neither path replaces or deletes the existing budget schema or its records.

The existing `dbo.Users`, `dbo.Roles`, and `dbo.UserRoleAssignments` tables remain the business profile and departmental authorization source. Each admin-provisioned account adds a `dbo.Users` row whose `IdentitySubject` matches its `AspNetUsers.Id`, plus a role/department assignment. Existing seed users and their financial request history remain unchanged and are not usable as login accounts.

## Roles and scope

- Administrators manage users but do not automatically receive financial access.
- Employees and Approvers receive a department-scoped assignment; their accessible budget and request data is restricted to that department.
- Finance Officers use the existing `Finance` role and a global assignment, which enables cross-department financial functions.
- Login and logout use Identity cookies; failed logins are locked out after repeated attempts. New user passwords follow the configured Identity password policy.

The admin user manager is available at `/admin/users` after signing in with the existing administrator. It creates an Identity account and its business profile together and does not display or log submitted passwords.

## Azure App Service with Managed Identity

### Azure SQL and App Service configuration

Keep local settings in the ignored `Workshop/appsettings.Development.json`; do not replace them with Azure values. For Azure, use a Linux App Service with the .NET 10 stack and set `ASPNETCORE_ENVIRONMENT=Production`. Configure these as App Service **Application settings** (environment variables), not in source control:

- `ConnectionStrings__MinistryLabBudget` = `Server=tcp:<sql-server>.database.windows.net,1433;Initial Catalog=MinistryLabDB;Encrypt=True;TrustServerCertificate=False;Authentication=Active Directory Managed Identity`
- `WEBSITE_RUN_FROM_PACKAGE` = `1`

Enable the App Service system-assigned managed identity. In Azure SQL, configure a Microsoft Entra administrator, allow the App Service to reach the SQL server (firewall outbound IPs or private endpoint/VNet), and create a database principal for the App Service identity in `MinistryLabDB`. Grant the database permissions required by the app. As a basic broad starting point, `db_datareader` and `db_datawriter` cover the app's business tables and Identity role maintenance; replace them with reviewed, table-specific grants where least privilege is required. Do not put SQL passwords, publish profiles, or administrator credentials in the repository.

The Azure database must contain the migrated `dbo` business schema, `dbo.vw_BudgetBalances`, and the Identity tables, with `ApplicationIdentityDbContext`'s migration recorded in `__EFMigrationsHistory`. Production deliberately does not run EF migrations or create/bootstrap an administrator. Migrate the database and verify the existing administrator before switching App Service traffic. The application validates that non-Development connections target `MinistryLabDB`, use Managed Identity, and validate the SQL TLS certificate. Production authentication cookies are HTTPS-only. Enable WebSockets for Blazor Interactive Server in App Service.

### GitHub Actions deployment

The manual workflow `.github/workflows/deploy-app-service.yml` builds and publishes the app and deploys only when explicitly run via **Actions > Deploy to Azure App Service > Run workflow**. Configure GitHub repository variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, and `AZURE_WEBAPP_NAME`; configure an Azure federated credential for this repository/workflow and grant its deployment identity permission to deploy to that App Service. This deployment identity is separate from the App Service's runtime managed identity, which accesses SQL. No deployment occurs until the workflow is manually invoked.
