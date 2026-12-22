using System.Net;
using System.Text.Json;

namespace CrudeTracker.Api.Tests;

/// <summary>
/// End-to-end over HTTP: what the web app actually sees from GET /api/crude/weekly.
/// </summary>
public class WeeklyEndpointTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public WeeklyEndpointTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<JsonElement[]> GetRows(string url)
    {
        var res = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.EnumerateArray().Select(e => e.Clone()).ToArray();
    }

    [Fact]
    public async Task NoParams_ReturnsSeriesRowsOldestFirst()
    {
        var rows = await GetRows("/api/crude/weekly");

        Assert.Equal(
            ["2026-10-02", "2026-10-09", "2026-10-16"],
            rows.Select(r => r.GetProperty("period").GetString()));
    }

    [Fact]
    public async Task JsonShape_MatchesWhatTheWebAppExpects()
    {
        // web/src/api.ts reads { seriesCode, period: "YYYY-MM-DD", value: number }.
        var first = (await GetRows("/api/crude/weekly"))[0];

        Assert.Equal("WCESTUS1", first.GetProperty("seriesCode").GetString());
        Assert.Equal("2026-10-02", first.GetProperty("period").GetString());
        Assert.Equal(JsonValueKind.Number, first.GetProperty("value").ValueKind);
        Assert.Equal(424134m, first.GetProperty("value").GetDecimal());
    }

    [Fact]
    public async Task FromAndToQueryString_FiltersInclusively()
    {
        var rows = await GetRows("/api/crude/weekly?from=2026-10-09&to=2026-10-16");

        Assert.Equal(
            ["2026-10-09", "2026-10-16"],
            rows.Select(r => r.GetProperty("period").GetString()));
    }

    [Fact]
    public async Task FromAfterTo_Returns400()
    {
        var res = await _client.GetAsync("/api/crude/weekly?from=2026-10-16&to=2026-10-02");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Theory]
    [InlineData("from=yesterday")]
    [InlineData("to=2026-13-01")]
    [InlineData("from=2026-02-30")]
    public async Task UnparseableDate_Returns400(string query)
    {
        var res = await _client.GetAsync($"/api/crude/weekly?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task UnknownRoute_Returns404()
    {
        var res = await _client.GetAsync("/api/crude/daily");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Cors_AllowsViteDevServer()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/crude/weekly");
        req.Headers.Add("Origin", "http://localhost:5173");

        var res = await _client.SendAsync(req);

        Assert.Equal("http://localhost:5173",
            Assert.Single(res.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Cors_DoesNotAllowOtherOrigins()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/crude/weekly");
        req.Headers.Add("Origin", "https://evil.example");

        var res = await _client.SendAsync(req);

        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
