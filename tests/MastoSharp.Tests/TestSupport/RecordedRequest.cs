namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>A request the <see cref="FakeHttpHandler"/> received.</summary>
public sealed record RecordedRequest(
    HttpMethod Method, Uri Uri, IReadOnlyDictionary<string, string> Headers, string? Body) {
    /// <summary>Gets a header's value, or null when the request did not carry it.</summary>
    public string? Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;
}
