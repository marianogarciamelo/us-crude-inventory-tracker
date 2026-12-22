using CrudeTracker.Core;

namespace CrudeTracker.Core.Tests;

public class ChangeCalculatorTests
{
    // Shared sample data, deliberately unsorted
    private static List<Observation> Sample() =>
    [
        new("WCESTUS1", new DateOnly(2026, 10, 2),  424134m),
        new("WCESTUS1", new DateOnly(2026, 10, 16), 412517m),
        new("WCESTUS1", new DateOnly(2026, 9, 18),  426398m),
        new("WCESTUS1", new DateOnly(2026, 10, 9),  415577m),
        new("WCESTUS1", new DateOnly(2026, 9, 25),  427320m),
    ];

    [Fact]
    public void Compute_EmptyList_ReturnsEmpty()
    {
        var result = ChangeCalculator.Compute(new List<Observation>());

        Assert.Empty(result);
    }

    [Fact]
    public void Compute_SingleObservation_ReturnsEmpty()
    {
        var observations = new List<Observation>
        {
            new("WCESTUS1", new DateOnly(2026, 10, 16), 412517m),
        };

        var result = ChangeCalculator.Compute(observations);

        Assert.Empty(result);
    }

    [Fact]
    public void Compute_FiveObservations_ReturnsFourChanges()
    {
        var result = ChangeCalculator.Compute(Sample());

        Assert.Equal(4, result.Count);
    }

    [Fact]
    public void Compute_UnsortedInput_FirstResultIsOldestChange()
    {
        var result = ChangeCalculator.Compute(Sample());

        Assert.Equal(new DateOnly(2026, 9, 25), result[0].Period);
        Assert.Equal(922m, result[0].Change);
    }

    [Fact]
    public void Compute_UnsortedInput_IncludesNewestWeek()
    {
        // Regression test: an off-by-one loop bound once dropped the newest week
        var result = ChangeCalculator.Compute(Sample());

        Assert.Equal(new DateOnly(2026, 10, 16), result[^1].Period);
        Assert.Equal(-3060m, result[^1].Change);
    }

    [Fact]
    public void Compute_ReturnsChangeForEveryConsecutivePair()
    {
        var result = ChangeCalculator.Compute(Sample());

        Assert.Equal(
            [922m, -3186m, -8557m, -3060m],
            result.Select(r => r.Change));
    }

    [Fact]
    public void Compute_CarriesCurrentWeekValueNotPrevious()
    {
        var result = ChangeCalculator.Compute(Sample());

        Assert.Equal(
            [427320m, 424134m, 415577m, 412517m],
            result.Select(r => r.Value));
    }

    [Fact]
    public void Compute_ResultsAreSortedOldestFirst()
    {
        var result = ChangeCalculator.Compute(Sample());

        Assert.Equal(result.OrderBy(r => r.Period).Select(r => r.Period), result.Select(r => r.Period));
    }

    [Fact]
    public void Compute_UnchangedValue_ReturnsZeroChange()
    {
        var observations = new List<Observation>
        {
            new("WCESTUS1", new DateOnly(2026, 10, 9),  415577m),
            new("WCESTUS1", new DateOnly(2026, 10, 16), 415577m),
        };

        var result = ChangeCalculator.Compute(observations);

        Assert.Equal(0m, Assert.Single(result).Change);
    }

    [Fact]
    public void Compute_KeepsDecimalPrecision()
    {
        var observations = new List<Observation>
        {
            new("WCESTUS1", new DateOnly(2026, 10, 9),  100.1m),
            new("WCESTUS1", new DateOnly(2026, 10, 16), 100.3m),
        };

        var result = ChangeCalculator.Compute(observations);

        Assert.Equal(0.2m, Assert.Single(result).Change);
    }

    [Fact]
    public void Compute_DoesNotMutateInput()
    {
        var input = Sample();
        var before = input.ToList();

        ChangeCalculator.Compute(input);

        Assert.Equal(before, input);
    }

    [Fact]
    public void Compute_ComparesToPreviousRowEvenAcrossGaps()
    {
        // A missing week is not filled in: the change is vs. the previous row we have.
        var observations = new List<Observation>
        {
            new("WCESTUS1", new DateOnly(2026, 9, 18), 426398m),
            new("WCESTUS1", new DateOnly(2026, 10, 2), 424134m),
        };

        var result = ChangeCalculator.Compute(observations);

        var only = Assert.Single(result);
        Assert.Equal(new DateOnly(2026, 10, 2), only.Period);
        Assert.Equal(-2264m, only.Change);
    }
}
