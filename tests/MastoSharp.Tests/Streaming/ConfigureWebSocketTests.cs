using System.Collections.Concurrent;
using System.Net.WebSockets;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Streaming;

/// <summary>
/// <see cref="StreamingOptions.ConfigureWebSocket"/> against a real WebSocket server on 127.0.0.1:
/// called once per connect, a reconnect included, and what it sets reaches the server.
/// </summary>
public class ConfigureWebSocketTests {
    private const string Token = "loopback-token";
    private const string HeaderName = "X-Live-Test";

    [Fact]
    public async Task TheHook_RunsOnEveryConnect_AndItsHeaderReachesTheServer() {
        var headers = new ConcurrentQueue<string>();
        var connections = 0;
        var stop = new TaskCompletionSource();

        await using var server = await LoopbackWebSocketServer.StartAsync(async context => {
            headers.Enqueue(context.Request.Headers[HeaderName].ToString());
            using var socket = await context.WebSockets.AcceptWebSocketAsync(Token);

            if (Interlocked.Increment(ref connections) == 1) {
                // The first socket is closed by the server, so the client reconnects.
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", default);

                return;
            }

            await stop.Task.WaitAsync(TimeSpan.FromSeconds(30)).ContinueWith(_ => { }, TaskScheduler.Default);
        });

        var calls = 0;

        try {
            await using var connection = await CreateClient(server).Streaming.ConnectAsync(new StreamingOptions {
                Multiplex = MultiplexMode.Multiplexed,
                ConfigureWebSocket = options => {
                    var call = Interlocked.Increment(ref calls);
                    options.SetRequestHeader(HeaderName, $"call-{call}");
                },
            });
            await using var reader = new StreamEventReader(connection);

            (await reader.NextAsync<ConnectedEvent>()).IsReconnect.Should().BeFalse();
            await reader.NextAsync<DisconnectedEvent>();
            (await reader.NextAsync<ConnectedEvent>()).IsReconnect.Should().BeTrue();
        } finally {
            stop.TrySetResult();
        }

        calls.Should().Be(2);
        headers.Should().Equal("call-1", "call-2");
    }

    [Fact]
    public async Task ASettingTheSocketRefuses_EndsTheReading_InsteadOfRetryingForever() {
        await using var server = await LoopbackWebSocketServer.StartAsync(_ => Task.CompletedTask);
        var calls = 0;

        await using var connection = await CreateClient(server).Streaming.ConnectAsync(new StreamingOptions {
            Multiplex = MultiplexMode.Multiplexed,
            ConfigureWebSocket = options => {
                Interlocked.Increment(ref calls);
                options.AddSubProtocol("not a token");
            },
        });
        await using var reader = new StreamEventReader(connection);

        await FluentActions.Awaiting(reader.MoveNextAsync).Should().ThrowAsync<ArgumentException>();
        calls.Should().Be(1);
        server.Handshakes.Should().BeEmpty();
    }

    [Fact]
    public async Task WithoutAHook_TheConnectionStillOpens() {
        var stop = new TaskCompletionSource();

        await using var server = await LoopbackWebSocketServer.StartAsync(async context => {
            using var socket = await context.WebSockets.AcceptWebSocketAsync(Token);
            await stop.Task.WaitAsync(TimeSpan.FromSeconds(30)).ContinueWith(_ => { }, TaskScheduler.Default);
        });

        try {
            await using var connection = await CreateClient(server).Streaming.ConnectAsync(
                new StreamingOptions { Multiplex = MultiplexMode.Multiplexed });
            await using var reader = new StreamEventReader(connection);

            await reader.NextAsync<ConnectedEvent>();
        } finally {
            stop.TrySetResult();
        }
    }

    private static MastodonClient CreateClient(LoopbackWebSocketServer server) =>
        new(server.BaseUri, Token, new MastodonClientOptions {
            Server = new ServerInfo { Software = ServerSoftware.Mastodon, ApiBaseUri = server.BaseUri },
        });
}
