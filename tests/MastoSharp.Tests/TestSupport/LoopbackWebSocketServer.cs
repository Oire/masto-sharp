using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// A real WebSocket server (Kestrel) on <c>127.0.0.1</c> and a port the system picks, answering
/// <c>/api/v1/streaming</c> with the test's handler. It records every handshake's
/// <c>Sec-WebSocket-Protocol</c> header and query.
/// </summary>
public sealed class LoopbackWebSocketServer: IAsyncDisposable {
    private readonly WebApplication app;
    private readonly ConcurrentQueue<(string? Subprotocols, string Query)> handshakes = new();

    private LoopbackWebSocketServer(WebApplication app, Uri baseUri) {
        this.app = app;
        BaseUri = baseUri;
    }

    /// <summary>Gets the server's address, <c>http://127.0.0.1:&lt;port&gt;/</c>.</summary>
    public Uri BaseUri { get; }

    /// <summary>Gets each handshake's <c>Sec-WebSocket-Protocol</c> header and query, oldest first.</summary>
    public IReadOnlyList<(string? Subprotocols, string Query)> Handshakes => [.. handshakes];

    /// <summary>Starts a server that answers the streaming path with <paramref name="handler"/>.</summary>
    public static async Task<LoopbackWebSocketServer> StartAsync(Func<HttpContext, Task> handler) {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseKestrel().UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        var app = builder.Build();
        app.UseWebSockets();

        LoopbackWebSocketServer? server = null;
        app.Map("/api/v1/streaming", async context => {
            var protocols = context.Request.Headers.SecWebSocketProtocol.ToString();
            server!.handshakes.Enqueue(
                (protocols.Length > 0 ? protocols : null, context.Request.QueryString.Value ?? string.Empty));
            await handler(context);
        });

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!
            .Addresses.Single();
        server = new LoopbackWebSocketServer(app, new Uri(address.EndsWith('/') ? address : address + "/"));

        return server;
    }

    public async ValueTask DisposeAsync() {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        try {
            await app.StopAsync(timeout.Token);
        } catch (OperationCanceledException) {
            // A handler still holding a socket open; disposing ends it.
        }

        await app.DisposeAsync();
    }
}
