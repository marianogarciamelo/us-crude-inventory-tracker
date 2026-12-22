using CrudeTracker.Core;
using CrudeTracker.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CrudeTracker.Api.Tests;

/// <summary>
/// Boots the real API (Program.cs: routing, model binding, JSON, CORS) in memory,
/// with Postgres swapped for an in-memory database seeded with sample weeks
/// (deliberately unsorted, plus one row from another series).
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program.cs refuses to start without this; the value is never used.
        builder.UseSetting("ConnectionStrings:CrudeTracker", "Host=unused");
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<CrudeTrackerDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<CrudeTrackerDbContext>>();
            services.AddDbContext<CrudeTrackerDbContext>(o => o.UseInMemoryDatabase(_dbName));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CrudeTrackerDbContext>();
        db.Observations.AddRange(
            new Observation("WCESTUS1", new DateOnly(2026, 10, 9), 415577m),
            new Observation("WCESTUS1", new DateOnly(2026, 10, 2), 424134m),
            new Observation("WCESTUS1", new DateOnly(2026, 10, 16), 412517m),
            new Observation("OTHER", new DateOnly(2026, 10, 2), 1m));
        db.SaveChanges();

        return host;
    }
}

internal static class ServiceCollectionExtensions
{
    public static void RemoveAll<T>(this IServiceCollection services)
    {
        foreach (var d in services.Where(d => d.ServiceType == typeof(T)).ToList())
            services.Remove(d);
    }
}
