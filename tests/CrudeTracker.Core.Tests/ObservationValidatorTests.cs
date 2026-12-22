using CrudeTracker.Core;

namespace CrudeTracker.Core.Tests;

public class ObservationValidatorTests
{
    [Fact]
    public void Validate_NegativeValue_Throws()
    {
        // Arrange: build a bad observation on purpose
        var bad = new Observation("WCESTUS1", new DateOnly(2026, 10, 23), -5m);

        // Act + Assert: calling Validate should throw
        Assert.Throws<InvalidDataException>(
            () => ObservationValidator.Validate(bad, "WCESTUS1"));
    }

    [Fact]
    public void Validate_WrongSeries_Throws()
    {
        var bad = new Observation("WRONGSERIES", new DateOnly(2026, 10, 23), 5m);

        Assert.Throws<InvalidDataException>(
            () => ObservationValidator.Validate(bad, "WCESTUS1")); //lambda function a fuynction with no name passed in to our throw
    }
    [Fact]
    public void Validate_ValidObservation_DoesNotThrow()
    {
        var good = new Observation("WCESTUS1", new DateOnly(2026, 10, 23), 10m);

        var ex = Record.Exception(() => ObservationValidator.Validate(good, "WCESTUS1")); //records if an exception is returned
        
        Assert.Null(ex); //check if it is null
    }

    [Fact]
    public void Validate_ZeroValue_DoesNotThrow()
    {
        var zero = new Observation("WCESTUS1", new DateOnly(2026, 10, 23), 0m);

        Assert.Null(Record.Exception(() => ObservationValidator.Validate(zero, "WCESTUS1")));
    }

    [Theory]
    [InlineData(-0.001)]
    [InlineData(-1)]
    [InlineData(-1000000)]
    public void Validate_AnyNegativeValue_Throws(double value)
    {
        var bad = new Observation("WCESTUS1", new DateOnly(2026, 10, 23), (decimal)value);

        Assert.Throws<InvalidDataException>(() => ObservationValidator.Validate(bad, "WCESTUS1"));
    }

    [Theory]
    [InlineData("wcestus1")] // series codes are case-sensitive
    [InlineData("")]
    [InlineData(" WCESTUS1")]
    public void Validate_SeriesMismatch_Throws(string series)
    {
        var bad = new Observation(series, new DateOnly(2026, 10, 23), 5m);

        Assert.Throws<InvalidDataException>(() => ObservationValidator.Validate(bad, "WCESTUS1"));
    }

    [Fact]
    public void Validate_NegativeValue_MessageNamesValueSeriesAndPeriod()
    {
        var bad = new Observation("WCESTUS1", new DateOnly(2026, 10, 23), -5m);

        var ex = Assert.Throws<InvalidDataException>(() => ObservationValidator.Validate(bad, "WCESTUS1"));

        Assert.Contains("-5", ex.Message);
        Assert.Contains("WCESTUS1", ex.Message);
        Assert.Contains(new DateOnly(2026, 10, 23).ToString(), ex.Message);
    }

    [Fact]
    public void Validate_WrongSeries_MessageNamesExpectedAndActual()
    {
        var bad = new Observation("WRONGSERIES", new DateOnly(2026, 10, 23), 5m);

        var ex = Assert.Throws<InvalidDataException>(() => ObservationValidator.Validate(bad, "WCESTUS1"));

        Assert.Contains("WCESTUS1", ex.Message);
        Assert.Contains("WRONGSERIES", ex.Message);
    }
}
