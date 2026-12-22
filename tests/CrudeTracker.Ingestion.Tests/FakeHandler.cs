using System.Net;

namespace CrudeTracker.Ingestion.Tests;

/// <summary>Answers every request with a canned response and remembers what was asked.</summary>
public sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
{
    public List<Uri> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Requests.Add(request.RequestUri!);
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }
}
