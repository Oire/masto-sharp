using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Http;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;
using Oire.MastoSharp.Tests.TestSupport;

namespace Oire.MastoSharp.Tests.Streaming;

/// <summary>
/// The library's own transport (<see cref="System.Net.WebSockets.ClientWebSocket"/>) against a real
/// WebSocket server on 127.0.0.1.
/// </summary>
public class LoopbackWebSocketTests {
    private const string Token = "loopback-token";

    [Fact]
    public async Task ARealHandshake_CarriesTheToken_SubscribesAndReceivesAStatus() {
        var subscribed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var server = await LoopbackWebSocketServer.StartAsync(async context => {
            using var socket = await context.WebSockets.AcceptWebSocketAsync(Token);
            var message = await ReceiveTextAsync(socket);
            subscribed.TrySetResult(message ?? string.Empty);

            var update = Fixture.Read("mastodon/stream-update.json");
            await socket.SendAsync(Encoding.UTF8.GetBytes(update), WebSocketMessageType.Text, true, default);

            // Wait for the client to close.
            while (await ReceiveTextAsync(socket) is not null) { }
        });

        await using var connection = await CreateClient(server).Streaming.ConnectAsync(
            new StreamingOptions { Multiplex = MultiplexMode.Multiplexed });
        await connection.SubscribeAsync(StreamName.User);
        await using var reader = new StreamEventReader(connection);

        await reader.NextAsync<ConnectedEvent>();
        var status = await reader.NextAsync<StatusEvent>();

        status.Status.Id.Should().Be("113598300000000001");
        status.Streams.Should().Equal("user");
        (await subscribed.Task.WaitAsync(TimeSpan.FromSeconds(10)))
            .Should().Be("""{"type":"subscribe","stream":"user"}""");
        server.Handshakes.Should().ContainSingle().Which.Subprotocols.Should().Be(Token);
        server.Handshakes[0].Query.Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WithTheTokenInTheQuery_OrNoToken_NoSubprotocolIsOffered(bool hasToken) {
        var stop = new TaskCompletionSource();

        await using var server = await LoopbackWebSocketServer.StartAsync(async context => {
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            await stop.Task.WaitAsync(TimeSpan.FromSeconds(30)).ContinueWith(_ => { }, TaskScheduler.Default);
        });

        try {
            await using var connection = await CreateClient(server, hasToken ? Token : null).Streaming.ConnectAsync(
                new StreamingOptions { Multiplex = MultiplexMode.Multiplexed, TokenInQuery = hasToken });
            await using var reader = new StreamEventReader(connection);

            await reader.NextAsync<ConnectedEvent>();
        } finally {
            stop.TrySetResult();
        }

        var handshake = server.Handshakes.Should().ContainSingle().Subject;
        handshake.Subprotocols.Should().BeNull();

        if (hasToken) {
            handshake.Query.Should().Be($"?access_token={Token}");
        } else {
            handshake.Query.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task AHandshakeAnsweredWith401_EndsTheReading_WithUnauthorized() {
        await using var server = await LoopbackWebSocketServer.StartAsync(context => {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        });

        await using var connection = await CreateClient(server).Streaming.ConnectAsync(
            new StreamingOptions { Multiplex = MultiplexMode.Multiplexed });
        await using var reader = new StreamEventReader(connection);

        await FluentActions.Awaiting(reader.MoveNextAsync).Should().ThrowAsync<MastodonUnauthorizedException>();
    }

    [Fact]
    public async Task ASilentServer_FailsTheKeepAlive_AndTheReaderHearsOfIt() {
        var stop = new TaskCompletionSource();

        await using var server = await LoopbackWebSocketServer.StartAsync(async context => {
            using var socket = await context.WebSockets.AcceptWebSocketAsync(Token);
            // Never reads, so never answers a ping.
            await stop.Task.WaitAsync(TimeSpan.FromSeconds(30)).ContinueWith(_ => { }, TaskScheduler.Default);
        });

        try {
            await using var connection = await CreateClient(server).Streaming.ConnectAsync(new StreamingOptions {
                Multiplex = MultiplexMode.Multiplexed,
                KeepAliveInterval = TimeSpan.FromSeconds(1),
                KeepAliveTimeout = TimeSpan.FromSeconds(1),
                MaxReconnectDelay = TimeSpan.FromSeconds(30),
            });
            await using var reader = new StreamEventReader(connection);
            await reader.NextAsync<ConnectedEvent>();
            var started = DateTime.UtcNow;

            var disconnected = await reader.NextAsync<DisconnectedEvent>();

            // ClientWebSocket's keep-alive timeout, not a close or another failure.
            // ClientWebSocket's keep-alive timeout, not a close or another failure.
            disconnected.Exception.Should().BeOfType<WebSocketException>();
            (DateTime.UtcNow - started).Should().BeLessThan(TimeSpan.FromSeconds(8));
        } finally {
            stop.TrySetResult();
        }
    }

    private static MastodonClient CreateClient(LoopbackWebSocketServer server, string? token = Token) =>
        new(server.BaseUri, token, new MastodonClientOptions {
            Server = new ServerInfo { Software = ServerSoftware.Mastodon, ApiBaseUri = server.BaseUri },
        });

    private static async Task<string?> ReceiveTextAsync(WebSocket socket) {
        var buffer = new byte[64 * 1024];
        using var message = new MemoryStream();

        while (true) {
            WebSocketReceiveResult result;

            try {
                result = await socket.ReceiveAsync(buffer, default);
            } catch (WebSocketException) {
                return null;
            }

            if (result.MessageType == WebSocketMessageType.Close) {
                return null;
            }

            message.Write(buffer, 0, result.Count);

            if (result.EndOfMessage) {
                return Encoding.UTF8.GetString(message.ToArray());
            }
        }
    }
}
