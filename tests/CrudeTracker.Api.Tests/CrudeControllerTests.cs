// Test suite for CrudeController.GetWeekly (from/to filtering + bad-request handling).
// Written by Claude Opus 5.5 (claude-opus-5-5), running in T3 Code via the Claude Code harness.
// Done directly in the main session, no subagents. 2026-12-07.

using CrudeTracker.Api.Controllers;
using CrudeTracker.Core;
using CrudeTracker.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrudeTracker.Api.Tests;

public class CrudeControllerTests
{
    // Fresh in-memory database per test, seeded with deliberately unsorted rows
    // plus one row from another series that the endpoint must never return.
    private static CrudeController CreateController()
    {
        var options = new DbContextOptionsBuilder<CrudeTrackerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new CrudeTrackerDbContext(options);
        db.Observations.AddRange(
            new Observation("WCESTUS1", new DateOnly(2026, 10, 2),  424134m),
            new Observation("WCESTUS1", new DateOnly(2026, 10, 16), 412517m),
            new Observation("WCESTUS1", new DateOnly(2026, 9, 18),  426398m),
            new Observation("WCESTUS1", new DateOnly(2026, 10, 9),  415577m),
            new Observation("WCESTUS1", new DateOnly(2026, 9, 25),  427320m),
            new Observation("OTHER",    new DateOnly(2026, 10, 2),  1m));
        db.SaveChanges();

        return new CrudeController(db);
    }

    private static List<Observation> OkRows(IActionResult result)
    {
        var ok = Assert.IsType<OkObjectResult>(result);
        return Assert.IsAssignableFrom<List<Observation>>(ok.Value);
    }

    [Fact]
    public async Task GetWeekly_FromAndToNull_ReturnsAllRowsSortedOldestFirst()
    {
        var rows = OkRows(await CreateController().GetWeekly(null, null));

        Assert.Equal(5, rows.Count);
        Assert.All(rows, r => Assert.Equal("WCESTUS1", r.SeriesCode));
        Assert.Equal(new DateOnly(2026, 9, 18), rows[0].Period);
        Assert.Equal(new DateOnly(2026, 10, 16), rows[^1].Period);
    }

    [Fact]
    public async Task GetWeekly_FromNull_ReturnsEverythingUpToTo()
    {
        var rows = OkRows(await CreateController().GetWeekly(null, new DateOnly(2026, 10, 2)));

        Assert.Equal(3, rows.Count);
        Assert.All(rows, r => Assert.True(r.Period <= new DateOnly(2026, 10, 2)));
        Assert.Equal(new DateOnly(2026, 10, 2), rows[^1].Period); // 'to' is inclusive
    }

    [Fact]
    public async Task GetWeekly_ToNull_ReturnsEverythingFromFrom()
    {
        var rows = OkRows(await CreateController().GetWeekly(new DateOnly(2026, 10, 2), null));

        Assert.Equal(3, rows.Count);
        Assert.All(rows, r => Assert.True(r.Period >= new DateOnly(2026, 10, 2)));
        Assert.Equal(new DateOnly(2026, 10, 2), rows[0].Period); // 'from' is inclusive
    }

    [Fact]
    public async Task GetWeekly_FromAndTo_ReturnsOnlyRowsInRange()
    {
        var rows = OkRows(await CreateController().GetWeekly(
            new DateOnly(2026, 9, 25), new DateOnly(2026, 10, 9)));

        Assert.Equal(
            [new DateOnly(2026, 9, 25), new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 9)],
            rows.Select(r => r.Period));
    }

    [Fact]
    public async Task GetWeekly_FromAfterTo_ReturnsBadRequest()
    {
        var result = await CreateController().GetWeekly(
            new DateOnly(2026, 10, 16), new DateOnly(2026, 9, 18));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetWeekly_FromEqualsTo_ReturnsThatSingleWeek()
    {
        var day = new DateOnly(2026, 10, 9);

        var rows = OkRows(await CreateController().GetWeekly(day, day));

        Assert.Equal(day, Assert.Single(rows).Period);
    }

    [Fact]
    public async Task GetWeekly_RangeBetweenWeeks_ReturnsEmptyOk()
    {
        // Valid range that just doesn't contain a report date: 200 with [], not 404.
        var rows = OkRows(await CreateController().GetWeekly(
            new DateOnly(2026, 10, 10), new DateOnly(2026, 10, 15)));

        Assert.Empty(rows);
    }

    [Fact]
    public async Task GetWeekly_RangeAfterAllData_ReturnsEmptyOk()
    {
        var rows = OkRows(await CreateController().GetWeekly(new DateOnly(2027, 1, 1), null));

        Assert.Empty(rows);
    }

    [Fact]
    public async Task GetWeekly_EmptyDatabase_ReturnsEmptyOk()
    {
        var options = new DbContextOptionsBuilder<CrudeTrackerDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var rows = OkRows(await new CrudeController(new CrudeTrackerDbContext(options)).GetWeekly(null, null));

        Assert.Empty(rows);
    }

    [Fact]
    public async Task GetWeekly_FromAfterTo_MessageNamesBothDates()
    {
        var result = await CreateController().GetWeekly(
            new DateOnly(2026, 10, 16), new DateOnly(2026, 9, 18));

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        var message = Assert.IsType<string>(bad.Value);
        Assert.Contains(new DateOnly(2026, 10, 16).ToString(), message);
        Assert.Contains(new DateOnly(2026, 9, 18).ToString(), message);
    }
}
