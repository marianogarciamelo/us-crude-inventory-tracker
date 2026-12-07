using CrudeTracker.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Connection string lives in user-secrets (dev), never in appsettings:
//   dotnet user-secrets set "ConnectionStrings:CrudeTracker" "Host=...;Password=..." --project src/CrudeTracker.Api
var connectionString = builder.Configuration.GetConnectionString("CrudeTracker")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:CrudeTracker not set. Use dotnet user-secrets (see comment in Program.cs).");

builder.Services.AddDbContext<CrudeTrackerDbContext>(options =>
    options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

builder.Services.AddControllers();

var app = builder.Build();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapControllers();
app.Run();
