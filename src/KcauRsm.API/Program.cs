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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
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
