using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MinistryLab.Components;
using MinistryLab.Data;
using MinistryLab.Services;

var builder = WebApplication.CreateBuilder(args);
// Interactive Server runs component event handlers in ASP.NET Core and sends UI updates to the browser.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorPages();
var connectionString = builder.Configuration.GetConnectionString("MinistryLabBudget")
    ?? throw new InvalidOperationException("Connection string 'MinistryLabBudget' is required. Configure ConnectionStrings__MinistryLabBudget for this environment.");
var sql = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
if (builder.Environment.IsDevelopment())
{
    // Fail before opening a connection if a local override targets another environment.
    if (sql.InitialCatalog != "MInistryLab_Day4_DB"
        || sql.DataSource != @"localhost\SQLEXPRESS"
        || !sql.IntegratedSecurity)
        throw new InvalidOperationException("Development requires localhost\\SQLEXPRESS, the MInistryLab_Day4_DB database, and Windows authentication.");
}
else
{
    if (sql.InitialCatalog != "MinistryLabDB")
        throw new InvalidOperationException("Non-development environments must connect to the Azure SQL database MinistryLabDB.");
    if (sql.Authentication != Microsoft.Data.SqlClient.SqlAuthenticationMethod.ActiveDirectoryManagedIdentity)
        throw new InvalidOperationException("Non-development environments require SQL Server Active Directory Managed Identity authentication.");
    if (!sql.Encrypt || sql.TrustServerCertificate)
        throw new InvalidOperationException("Non-development SQL connections must use encryption and validate the server certificate.");
}

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

// Keep Identity's tables in the same database but in a separate context so existing financial tables are untouched.
builder.Services.AddDbContextFactory<BudgetDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDbContext<ApplicationIdentityDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddEntityFrameworkStores<ApplicationIdentityDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddSingleton<LedgerChangeNotifier>();
builder.Services.AddScoped<ILedger, EfCoreLedger>();
builder.Services.AddScoped<IUserAccessService, UserAccessService>();
builder.Services.AddScoped<UserProvisioningService>();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
    await IdentityBootstrap.InitializeAsync(
        scope.ServiceProvider,
        app.Configuration,
        builder.Environment.IsDevelopment());

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorPages();
// The browser downloads CSV through a normal HTTP request, independently of the interactive circuit.
app.MapGet("/reports/summary.csv", SummaryExport.Download).RequireAuthorization();
app.MapBudgetApi();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

