using KcauRsm.API;
using KcauRsm.API.Endpoints.Requests;
using KcauRsm.API.Endpoints.Categories;
using KcauRsm.API.Endpoints.Authentication;
using KcauRsm.API.Endpoints.StaffRequests;
using KcauRsm.API.Endpoints.Admin;
using KcauRsm.Application;
using KcauRsm.Infrastructure;
using KcauRsm.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddApplication();

var connectionString =
    Environment.GetEnvironmentVariable("KCAURSM_DB_CONNECTION")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database connection string is not configured. " +
        "Set KCAURSM_DB_CONNECTION.");
}

var isDevelopment = builder.Environment.IsDevelopment();
var identityProvisioning = new IdentityProvisioningOptions(
    isDevelopment,
    ReadDemoAccounts(builder.Configuration, isDevelopment, "Students"),
    ReadDemoAccounts(builder.Configuration, isDevelopment, "Staff"),
    ReadDemoAccounts(builder.Configuration, isDevelopment, "Administrators"));

builder.Services.AddInfrastructure(connectionString, identityProvisioning);
builder.Services.AddHostedService<IdentityInitializerHostedService>();
builder.Services.AddAuthorization();

var frontendOrigins = builder.Configuration
    .GetSection("Frontend:AllowedOrigins")
    .Get<string[]>() ?? [];
if (builder.Environment.IsDevelopment())
{
    frontendOrigins = frontendOrigins
        .Concat(["http://localhost:5173", "http://127.0.0.1:5173"])
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    if (frontendOrigins.Length > 0)
        policy.WithOrigins(frontendOrigins).AllowAnyHeader().AllowAnyMethod();
}));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapLoginEndpoint();
app.MapRefreshTokenEndpoint();
app.MapSubmitRequestEndpoint();
app.MapStaffRequestEndpoints();
app.MapTrackRequestEndpoint();
app.MapGetActiveCategoriesEndpoint();
app.MapGetAdminDashboardEndpoint();

app.Run();

static IReadOnlyList<DemoIdentityAccountOptions> ReadDemoAccounts(
    IConfiguration configuration,
    bool isDevelopment,
    string group)
{
    if (!isDevelopment)
        return [];

    var section = configuration.GetSection($"Identity:DemoAccounts:{group}");
    if (!section.Exists())
        return [];

    if (section["Email"] is not null || section["Password"] is not null)
        return [new DemoIdentityAccountOptions(section["Email"], section["Password"])];

    return section.GetChildren()
        .Select(account => new DemoIdentityAccountOptions(account["Email"], account["Password"]))
        .ToArray();
}
