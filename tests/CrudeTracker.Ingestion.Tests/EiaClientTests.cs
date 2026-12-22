using System.Net;
using CrudeTracker.Core;

namespace CrudeTracker.Ingestion.Tests;

public class EiaClientTests
{
    private const string Series = "WCESTUS1";

    // Trimmed copy of a real /v2/petroleum/stoc/wstk/data response: newest first,
    // values as strings, plus extra fields we don't map.
    private const string RealisticJson = """
        {
          "response": {
            "total": "3",
            "dateFormat": "YYYY-MM-DD",
            "frequency": "weekly",
            "data": [
              { "period": "2026-10-16", "duoarea": "NUS", "series": "WCESTUS1", "series-description": "U.S. Ending Stocks excluding SPR of Crude Oil (Thousand Barrels)", "value": "412517", "units": "MBBL" },
              { "period": "2026-10-09", "duoarea": "NUS", "series": "WCESTUS1", "series-description": "U.S. Ending Stocks excluding SPR of Crude Oil (Thousand Barrels)", "value": "415577", "units": "MBBL" },
              { "period": "2026-10-02", "duoarea": "NUS", "series": "WCESTUS1", "series-description": "U.S. Ending Stocks excluding SPR of Crude Oil (Thousand Barrels)", "value": "424134", "units": "MBBL" }
            ]
          },
          "request": { "command": "/v2/petroleum/stoc/wstk/data/" },
          "apiVersion": "2.1.8"
        }
        """;

    private static (EiaClient client, FakeHandler handler) Create(string body, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new FakeHandler(status, body);
        return (new EiaClient("test-key", new HttpClient(handler)), handler);
    }

    private static string Rows(string rows) => $$"""{ "response": { "data": [ {{rows}} ] } }""";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Constructor_MissingApiKey_Throws(string? key)
    {
        Assert.Throws<ArgumentException>(() => new EiaClient(key!));
    }

    [Fact]
    public async Task FetchAsync_RealisticResponse_MapsEveryRow()
    {
        var (client, _) = Create(RealisticJson);

        var result = await client.FetchAsync(Series);

        Assert.Equal(
            [
                new Observation(Series, new DateOnly(2026, 10, 16), 412517m),
                new Observation(Series, new DateOnly(2026, 10, 9), 415577m),
                new Observation(Series, new DateOnly(2026, 10, 2), 424134m),
            ],
            result);
    }

    [Fact]
    public async Task FetchAsync_NumericValues_AreAcceptedToo()
    {
        var (client, _) = Create(Rows("""{ "period": "2026-10-16", "series": "WCESTUS1", "value": 412517.5 }"""));

        var result = await client.FetchAsync(Series);

        Assert.Equal(412517.5m, Assert.Single(result).Value);
    }

    [Fact]
    public async Task FetchAsync_RequestsWeeklyDataForTheSeriesWithApiKey()
    {
        var (client, handler) = Create(RealisticJson);

        await client.FetchAsync(Series);

        var uri = Assert.Single(handler.Requests);
        var query = Uri.UnescapeDataString(uri.Query);
        Assert.Equal("api.eia.gov", uri.Host);
        Assert.Equal("/v2/petroleum/stoc/wstk/data/", uri.AbsolutePath);
        Assert.Contains("api_key=test-key", query);
        Assert.Contains("frequency=weekly", query);
        Assert.Contains("facets[series][]=WCESTUS1", query);
        Assert.Contains("length=5000", query);
    }

    [Fact]
    public async Task FetchAsync_NoResponseObject_ThrowsWithHint()
    {
        // What EIA sends back for a bad API key: an error object, no "response".
        var (client, _) = Create("""{ "error": "API_KEY_INVALID" }""");

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => client.FetchAsync(Series));
        Assert.Contains("no data", ex.Message);
    }

    [Fact]
    public async Task FetchAsync_NullData_Throws()
    {
        var (client, _) = Create("""{ "response": { "data": null } }""");

        await Assert.ThrowsAsync<InvalidDataException>(() => client.FetchAsync(Series));
    }

    [Fact]
    public async Task FetchAsync_ZeroRows_Throws()
    {
        var (client, _) = Create("""{ "response": { "data": [] } }""");

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => client.FetchAsync(Series));
        Assert.Contains("zero rows", ex.Message);
    }

    [Fact]
    public async Task FetchAsync_NegativeValue_FailsValidation()
    {
        var (client, _) = Create(Rows("""{ "period": "2026-10-16", "series": "WCESTUS1", "value": "-1" }"""));

        await Assert.ThrowsAsync<InvalidDataException>(() => client.FetchAsync(Series));
    }

    [Fact]
    public async Task FetchAsync_RowFromOtherSeries_FailsValidation()
    {
        var (client, _) = Create(Rows("""
            { "period": "2026-10-16", "series": "WCESTUS1", "value": "1" },
            { "period": "2026-10-09", "series": "WCSSTUS1", "value": "1" }
            """));

        await Assert.ThrowsAsync<InvalidDataException>(() => client.FetchAsync(Series));
    }

    [Fact]
    public async Task FetchAsync_BadPeriod_Throws()
    {
        var (client, _) = Create(Rows("""{ "period": "not-a-date", "series": "WCESTUS1", "value": "1" }"""));

        await Assert.ThrowsAsync<FormatException>(() => client.FetchAsync(Series));
    }

    [Fact]
    public async Task FetchAsync_MalformedJson_Throws()
    {
        var (client, _) = Create("<html>gateway timeout</html>");

        await Assert.ThrowsAnyAsync<System.Text.Json.JsonException>(() => client.FetchAsync(Series));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task FetchAsync_HttpError_Throws(HttpStatusCode status)
    {
        var (client, _) = Create("""{ "error": "nope" }""", status);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.FetchAsync(Series));
    }
}
