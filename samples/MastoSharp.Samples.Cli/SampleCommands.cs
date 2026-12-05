using System.ComponentModel;
using System.Diagnostics;
using Oire.MastoSharp.Auth;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;
using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Samples.Cli;

/// <summary>The sample's commands, each returning the process's exit code.</summary>
internal static class SampleCommands {
    private const int HomeCount = 20;
    private const int MaxMissedPosts = 200;

    /// <summary>Detects the server behind an address and prints what it found.</summary>
    public static async Task<int> DetectAsync(string address, CancellationToken cancellationToken) {
        var server = await new ServerDetector().DetectAsync(address, cancellationToken);

        Console.WriteLine($"Software: {server.Software}");
        Console.WriteLine($"Software name as reported: {server.SoftwareName}");
        Console.WriteLine($"Version: {server.RawVersion}");
        Console.WriteLine($"Parsed version: {server.Version?.ToString() ?? "none"}");
        Console.WriteLine($"Mastodon API version: {server.MastodonApiVersion?.ToString() ?? "none"}");
        Console.WriteLine($"API base URI: {server.ApiBaseUri}");
        Console.WriteLine($"Account domain: {server.AccountDomain}");
        Console.WriteLine($"Title: {server.Instance?.Title ?? "unknown"}");
        var formats = server.PostFormats.Count == 0 ? "plain text only" : string.Join(", ", server.PostFormats);
        Console.WriteLine($"Post formats: {formats}");

        foreach (var feature in (ReadOnlySpan<ServerFeature>)[
            ServerFeature.GroupedNotifications, ServerFeature.StreamingMultiplex, ServerFeature.QuotesWrite]) {
            Console.WriteLine($"{feature}: {ServerFeatures.Get(server, feature)}");
        }

        return 0;
    }

    /// <summary>
    /// Signs in: registers an app, sends the user to the server's authorization page, and
    /// exchanges the code it gives back for a token, through the loopback listener or a code the
    /// user pastes.
    /// </summary>
    public static async Task<int> SignInAsync(string address, bool outOfBand, CancellationToken cancellationToken) {
        var server = await DetectAndReportAsync(address, cancellationToken);
        var authorization = new MastodonAuthorization();
        var scopes = new OAuthScopes(OAuthScopes.Read);
        await using var listener = new LoopbackRedirectListener();

        Uri redirectUri;

        if (outOfBand) {
            redirectUri = AuthorizationRequest.OutOfBandRedirectUri;
        } else {
            listener.Start();
            redirectUri = listener.RedirectUri;
        }

        var app = await authorization.RegisterAppAsync(
            server.ApiBaseUri,
            new AppRegistrationParameters {
                ClientName = "MastoSharp sample",
                RedirectUris = [redirectUri],
                Scopes = scopes,
            },
            cancellationToken);
        var metadata = await authorization.GetServerMetadataAsync(server.ApiBaseUri, cancellationToken);
        var request = MastodonAuthorization.CreateAuthorizationRequest(
            server.ApiBaseUri, app, redirectUri, scopes, metadata);

        Console.WriteLine("Open this address in a browser and allow access:");
        Console.WriteLine(request.Url.AbsoluteUri);
        OpenInBrowser(request.Url);

        string code;

        if (outOfBand) {
            Console.WriteLine(
                "Then paste the code the server shows, or the whole address it sent you to, and press Enter, "
                + "or press Ctrl+C to give up:");
            var pasted = Console.ReadLine();

            if (pasted is null) {
                // Ctrl+C (or the end of the input) while waiting: the same outcome as Ctrl+C anywhere else.
                Console.WriteLine("Stopped.");

                return 0;
            }

            if (string.IsNullOrWhiteSpace(pasted)) {
                Console.Error.WriteLine("No code was pasted.");

                return 1;
            }

            code = MastodonAuthorization.ParseCode(pasted);
        } else {
            Console.WriteLine("Waiting for the browser to come back; press Ctrl+C to give up.");
            code = await listener.WaitForCodeAsync(request.State, cancellationToken);
        }

        var token = await authorization.ExchangeCodeAsync(app, request, code, cancellationToken);

        Console.WriteLine(
            "Signed in. Your access token follows. Keep it secret: anyone who has it can use your account.");
        Console.WriteLine(token.AccessToken);

        return 0;
    }

    /// <summary>Prints the newest posts of the home timeline.</summary>
    public static async Task<int> HomeAsync(string address, string token, CancellationToken cancellationToken) {
        var (client, _) = await ConnectAsync(address, token, cancellationToken);
        var page = await client.Timelines.GetHomeAsync(
            paging: Paging.Latest(HomeCount), cancellationToken: cancellationToken);

        if (page.Items.Count == 0) {
            Console.WriteLine("The home timeline is empty.");
        }

        foreach (var status in page.Items) {
            Display.PrintStatus(status);
        }

        return 0;
    }

    /// <summary>Prints a post with the posts it replies to and the replies to it.</summary>
    public static async Task<int> ThreadAsync(
        string address, string token, string statusId, CancellationToken cancellationToken) {
        var (client, _) = await ConnectAsync(address, token, cancellationToken);
        var status = await client.Statuses.GetAsync(statusId, cancellationToken);
        var context = await client.Statuses.GetContextAsync(statusId, cancellationToken);

        Console.WriteLine($"Ancestors: {context.Ancestors.Count}");

        foreach (var ancestor in context.Ancestors) {
            Display.PrintStatus(ancestor);
        }

        Console.WriteLine("The post:");
        Display.PrintStatus(status);
        Console.WriteLine($"Replies: {context.Descendants.Count}");

        foreach (var reply in context.Descendants) {
            Display.PrintStatus(reply);
        }

        return 0;
    }

    /// <summary>
    /// Prints the user stream until Ctrl+C, and after a reconnect, the posts it missed while it was
    /// disconnected.
    /// </summary>
    public static async Task<int> StreamAsync(string address, string token, CancellationToken cancellationToken) {
        var (client, server) = await ConnectAsync(address, token, cancellationToken);

        // The newest post already seen, from where to fill a gap after a reconnect.
        var newest = await client.Timelines.GetHomeAsync(
            paging: Paging.Latest(1), cancellationToken: cancellationToken);
        var newestId = newest.Items.Count > 0 ? newest.Items[0].Id : null;

        await using var connection = await client.Streaming.ConnectAsync(
            new StreamingOptions { Instance = server.Instance }, cancellationToken);
        await connection.SubscribeAsync(StreamName.User, cancellationToken);
        Console.WriteLine($"Streaming ({connection.Mode}); press Ctrl+C to stop.");

        await foreach (var streamEvent in connection.ReadEventsAsync(cancellationToken)) {
            switch (streamEvent) {
                case StatusEvent { Status: var status }:
                    Display.PrintStatus(status);
                    newestId = status.Id;
                    break;
                case StatusEditEvent { Status: var status }:
                    Console.WriteLine($"Edited, {status.Id}:");
                    Display.PrintStatus(status);
                    break;
                case DeleteEvent { StatusId: var statusId }:
                    Console.WriteLine($"Deleted: {statusId}");
                    break;
                case NotificationEvent { Notification: var notification }:
                    Console.WriteLine($"Notification: {notification.Type} from {notification.Account.Acct}");
                    break;
                case ConnectedEvent { IsReconnect: false }:
                    Console.WriteLine("Connected.");
                    break;
                case ConnectedEvent:
                    Console.WriteLine("Reconnected.");
                    newestId = await FillGapAsync(client, newestId, cancellationToken);
                    break;
                case DisconnectedEvent { Exception: var exception, RetryIn: var retryIn }:
                    Console.WriteLine(
                        $"Disconnected{(exception is null ? "" : $" ({exception.Message})")}; "
                        + $"trying again in {retryIn.TotalSeconds:0.#} seconds.");
                    break;
                case EventsDroppedEvent { Count: var count }:
                    Console.WriteLine($"{count} events were dropped while reading fell behind.");
                    newestId = await FillGapAsync(client, newestId, cancellationToken);
                    break;
                case StreamErrorEvent { Error: var error }:
                    Console.WriteLine($"The server reported an error: {error}");
                    break;
                case UnknownStreamEvent { EventName: var name }:
                    Console.WriteLine($"Event not shown: {name}");
                    break;
                default:
                    Console.WriteLine($"Event: {streamEvent.GetType().Name}");
                    break;
            }
        }

        return 0;
    }

    // Prints the home posts newer than the newest one seen, and returns the new newest ID.
    private static async Task<string?> FillGapAsync(
        MastodonClient client, string? newestId, CancellationToken cancellationToken) {
        if (newestId is null) {
            return null;
        }

        var missed = await Pagination.FetchNewerAsync(
            (paging, token) => client.Timelines.GetHomeAsync(paging: paging, cancellationToken: token),
            newestId, MaxMissedPosts, cancellationToken);

        Console.WriteLine($"Missed while disconnected: {missed.Items.Count} posts.");

        foreach (var status in missed.Items) {
            Display.PrintStatus(status);
        }

        if (!missed.Complete) {
            Console.WriteLine($"There were more than {MaxMissedPosts}; run home for the newest.");
        }

        return missed.Items.Count > 0 ? missed.Items[^1].Id : newestId;
    }

    private static async Task<ServerInfo> DetectAndReportAsync(string address, CancellationToken cancellationToken) {
        var server = await new ServerDetector().DetectAsync(address, cancellationToken);
        Console.WriteLine($"Server: {server.Software} {server.RawVersion} at {server.ApiBaseUri}");

        return server;
    }

    private static async Task<(MastodonClient Client, ServerInfo Server)> ConnectAsync(
        string address, string token, CancellationToken cancellationToken) {
        var server = await DetectAndReportAsync(address, cancellationToken);

        // The detected server goes into the options, so the client does not detect it again.
        return (new MastodonClient(server.ApiBaseUri, token, new MastodonClientOptions { Server = server }), server);
    }

    private static void OpenInBrowser(Uri url) {
        try {
            using var process = Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
        } catch (Exception exception) when (exception is Win32Exception or InvalidOperationException
            or PlatformNotSupportedException) {
            Console.WriteLine("The browser could not be opened; copy the address above into one.");
        }
    }
}
