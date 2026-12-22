using CrudeTracker.Core;
using Microsoft.EntityFrameworkCore;

namespace CrudeTracker.Data.Tests;

public class CrudeTrackerDbContextTests : IDisposable
{
    private readonly SqliteDb _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    [Fact]
    public async Task Model_SeedsWcestus1Series()
    {
        await using var db = _sqlite.NewContext();

        var series = await db.Series.SingleAsync();

        Assert.Equal(
            new Series("WCESTUS1", "U.S. Ending Stocks excluding SPR of Crude Oil", "Thousand Barrels"),
            series);
    }

    [Fact]
    public void Model_MapsToSnakeCaseTableNames()
    {
        using var db = _sqlite.NewContext();

        Assert.Equal("series", db.Model.FindEntityType(typeof(Series))!.GetTableName());
        Assert.Equal("observations", db.Model.FindEntityType(typeof(Observation))!.GetTableName());
    }

    [Fact]
    public void Model_ObservationKeyIsSeriesCodeAndPeriod()
    {
        using var db = _sqlite.NewContext();

        var key = db.Model.FindEntityType(typeof(Observation))!.FindPrimaryKey()!;

        Assert.Equal(["SeriesCode", "Period"], key.Properties.Select(p => p.Name));
    }

    [Fact]
    public void Model_DeletingSeriesWithObservationsIsRestricted()
    {
        using var db = _sqlite.NewContext();

        var fk = Assert.Single(db.Model.FindEntityType(typeof(Observation))!.GetForeignKeys());

        Assert.Equal(typeof(Series), fk.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public async Task Database_RejectsDeletingSeriesThatHasObservations()
    {
        await using (var db = _sqlite.NewContext())
        {
            db.Observations.Add(new Observation("WCESTUS1", new DateOnly(2026, 10, 2), 1m));
            await db.SaveChangesAsync();
        }

        await using var fresh = _sqlite.NewContext();
        fresh.Series.Remove(await fresh.Series.SingleAsync());

        await Assert.ThrowsAsync<DbUpdateException>(() => fresh.SaveChangesAsync());
    }

    [Fact]
    public void Migrations_HaveNoPendingModelChanges()
    {
        // Fails when someone edits the model but forgets `dotnet ef migrations add`.
        // Checked against the Npgsql provider, which the migrations were generated for.
        var options = new DbContextOptionsBuilder<CrudeTrackerDbContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options;
        using var db = new CrudeTrackerDbContext(options);

        Assert.False(db.Database.HasPendingModelChanges());
    }
}
