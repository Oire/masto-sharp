namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>Routes for the documents server detection reads, over a <see cref="FakeHttpHandler"/>.</summary>
public static class ServerRoutes {
    /// <summary>
    /// Serves <c>/.well-known/nodeinfo</c> on a host from a links fixture, and the NodeInfo document
    /// it links to (<c>/nodeinfo/2.0</c> or <c>/nodeinfo/2.1</c> on <c>social.example.com</c>) from
    /// another.
    /// </summary>
    public static FakeHttpHandler WithNodeInfo(
        this FakeHttpHandler handler, string host, string linksFixture, string documentFixture,
        string schema = "2.0") {
        handler.On(HttpMethod.Get, $"https://{host}/.well-known/nodeinfo").WithFixture(linksFixture);
        handler.On(HttpMethod.Get, $"https://social.example.com/nodeinfo/{schema}").WithFixture(documentFixture);

        return handler;
    }

    /// <summary>Serves the instance document v2 on a host from a fixture.</summary>
    public static FakeHttpHandler WithInstanceV2(this FakeHttpHandler handler, string host, string fixture) {
        handler.On(HttpMethod.Get, $"https://{host}/api/v2/instance").WithFixture(fixture);

        return handler;
    }

    /// <summary>Serves the instance document v1 on a host from a fixture.</summary>
    public static FakeHttpHandler WithInstanceV1(this FakeHttpHandler handler, string host, string fixture) {
        handler.On(HttpMethod.Get, $"https://{host}/api/v1/instance").WithFixture(fixture);

        return handler;
    }

    /// <summary>Creates options over the handler, for <c>ServerDetector</c> and the client.</summary>
    public static MastodonClientOptions CreateOptions(this FakeHttpHandler handler) =>
        new() { HttpClient = handler.CreateClient() };
}
