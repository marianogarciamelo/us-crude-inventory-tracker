using CrudeTracker.Core;
using Microsoft.EntityFrameworkCore;

namespace CrudeTracker.Data.Tests;

public class ObservationRepositoryTests : IDisposable
{
    private const string Series = "WCESTUS1";
    private readonly SqliteDb _sqlite = new();

    public void Dispose() => _sqlite.Dispose();

    private static Observation Obs(int year, int month, int day, decimal value = 400000m) =>
        new(Series, new DateOnly(year, month, day), value);

    [Fact]
    public async Task GetExistingDatesAsync_EmptyTable_ReturnsEmptySet()
    {
        await using var db = _sqlite.NewContext();

        var dates = await new ObservationRepository(db).GetExistingDatesAsync(Series);

        Assert.Empty(dates);
    }

    [Fact]
    public async Task AddObservationsAsync_ReturnsNumberOfRowsWritten()
    {
        await using var db = _sqlite.NewContext();

        var written = await new ObservationRepository(db).AddObservationsAsync(
            [Obs(2026, 10, 2), Obs(2026, 10, 9), Obs(2026, 10, 16)]);

        Assert.Equal(3, written);
    }

    [Fact]
    public async Task AddObservationsAsync_EmptyList_WritesNothing()
    {
        await using var db = _sqlite.NewContext();

        var written = await new ObservationRepository(db).AddObservationsAsync([]);

        Assert.Equal(0, written);
        Assert.Equal(0, await db.Observations.CountAsync());
    }

    [Fact]
    public async Task AddObservationsAsync_PersistsValuesExactly()
    {
        await using (var db = _sqlite.NewContext())
        {
            await new ObservationRepository(db).AddObservationsAsync([Obs(2026, 10, 16, 412517m)]);
        }

        await using var fresh = _sqlite.NewContext();
        var saved = await fresh.Observations.SingleAsync();
        Assert.Equal(Obs(2026, 10, 16, 412517m), saved);
    }

    [Fact]
    public async Task GetExistingDatesAsync_ReturnsDatesThatWereAdded()
    {
        await using (var db = _sqlite.NewContext())
        {
            await new ObservationRepository(db).AddObservationsAsync([Obs(2026, 10, 2), Obs(2026, 10, 9)]);
        }

        await using var fresh = _sqlite.NewContext();
        var dates = await new ObservationRepository(fresh).GetExistingDatesAsync(Series);

        Assert.Equal([new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 9)], dates.Order());
    }

    [Fact]
    public async Task GetExistingDatesAsync_OnlyReturnsRequestedSeries()
    {
        await using (var db = _sqlite.NewContext())
        {
            db.Series.Add(new Series("OTHER", "Some other series", "Barrels"));
            db.Observations.Add(new Observation("OTHER", new DateOnly(2026, 1, 2), 1m));
            await db.SaveChangesAsync();
            await new ObservationRepository(db).AddObservationsAsync([Obs(2026, 10, 2)]);
        }

        await using var fresh = _sqlite.NewContext();
        var dates = await new ObservationRepository(fresh).GetExistingDatesAsync(Series);

        Assert.Equal([new DateOnly(2026, 10, 2)], dates);
    }

    [Fact]
    public async Task GetExistingDatesAsync_UnknownSeries_ReturnsEmptySet()
    {
        await using (var db = _sqlite.NewContext())
        {
            await new ObservationRepository(db).AddObservationsAsync([Obs(2026, 10, 2)]);
        }

        await using var fresh = _sqlite.NewContext();
        Assert.Empty(await new ObservationRepository(fresh).GetExistingDatesAsync("NOPE"));
    }

    [Fact]
    public async Task AddObservationsAsync_DuplicateSeriesAndPeriod_Throws()
    {
        // (series_code, period) is the primary key: ingestion must filter out
        // existing dates first (see Ingestion/Program.cs) or the insert fails.
        await using (var db = _sqlite.NewContext())
        {
            await new ObservationRepository(db).AddObservationsAsync([Obs(2026, 10, 2, 1m)]);
        }

        await using var fresh = _sqlite.NewContext();
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new ObservationRepository(fresh).AddObservationsAsync([Obs(2026, 10, 2, 2m)]));
    }

    [Fact]
    public async Task AddObservationsAsync_UnknownSeries_ViolatesForeignKey()
    {
        await using var db = _sqlite.NewContext();

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new ObservationRepository(db).AddObservationsAsync(
                [new Observation("NOT_SEEDED", new DateOnly(2026, 10, 2), 1m)]));
    }

    [Fact]
    public async Task IngestionFlow_FilteringByExistingDates_AddsOnlyNewWeeks()
    {
        // Mirrors Ingestion/Program.cs: fetch everything, skip dates already stored.
        await using (var db = _sqlite.NewContext())
        {
            await new ObservationRepository(db).AddObservationsAsync([Obs(2026, 10, 2), Obs(2026, 10, 9)]);
        }

        List<Observation> fetched = [Obs(2026, 10, 2), Obs(2026, 10, 9), Obs(2026, 10, 16)];

        await using var fresh = _sqlite.NewContext();
        var repo = new ObservationRepository(fresh);
        var existing = await repo.GetExistingDatesAsync(Series);
        var written = await repo.AddObservationsAsync(fetched.Where(o => !existing.Contains(o.Period)).ToList());

        Assert.Equal(1, written);
        Assert.Equal(3, await fresh.Observations.CountAsync());
    }
}
