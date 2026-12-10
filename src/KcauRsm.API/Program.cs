using KcauRsm.API.Endpoints.Requests;
using KcauRsm.API.Endpoints.Categories;
using KcauRsm.Application;
using KcauRsm.Infrastructure;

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

builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapSubmitRequestEndpoint();
app.MapTrackRequestEndpoint();
app.MapGetActiveCategoriesEndpoint();

app.Run();
