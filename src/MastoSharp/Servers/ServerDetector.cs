using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization.Metadata;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Servers;

/// <summary>
/// Finds the server behind what a user typed (a domain, an address, or a handle such as
/// <c>@alice@example.com</c>): the software it runs and its version, the host that serves the API
/// (which on a split-domain server differs from the domain in its handles), its instance document
/// and the post formats it accepts. It is stateless, safe to call from several threads at once,
/// and not disposable: without a caller's <see cref="HttpClient"/> it shares the library's
/// process-wide one.
/// </summary>
/// <remarks>
/// <para>The steps, in order:</para>
/// <list type="number">
/// <item><description>
/// Read the address: a handle gives a user and a domain; an address or a bare domain gives a host
/// (<c>https</c> unless the address names another scheme).
/// </description></item>
/// <item><description>
/// Fetch <c>/.well-known/nodeinfo</c> on that host, take the NodeInfo 2.1 link (else 2.0) and
/// fetch the document; the host of its final address, after any redirect, is the candidate API
/// host.
/// </description></item>
/// <item><description>
/// When the host has no NodeInfo: for a handle, ask WebFinger on its domain and take the host of
/// its <c>self</c> link; for a domain (or when WebFinger fails), read <c>/.well-known/host-meta</c>
/// and take the host of its <c>lrdd</c> template; then fetch NodeInfo there.
/// </description></item>
/// <item><description>
/// Fetch the instance document (v2, else v1) on the candidate host, else on the typed host; the
/// host that answers is <see cref="ServerInfo.ApiBaseUri"/>.
/// </description></item>
/// <item><description>
/// Name the software: from NodeInfo; without it, from the instance document (the
/// <c>compatible;</c> version of Akkoma, Pleroma, Mitra and Sharkey, which names the software and
/// its own version, a <c>source_url</c> naming GoToSocial's or Mastodon's
/// repository, or a version that can only be Mastodon's), else
/// <see cref="ServerSoftware.Unidentified"/>.
/// </description></item>
/// </list>
/// <para>A step that fails falls through to the next.</para>
/// </remarks>
public sealed partial class ServerDetector {
    private const string NodeInfoPath = "/.well-known/nodeinfo";
    private const string HostMetaPath = "/.well-known/host-meta";
    private const string WebFingerPath = "/.well-known/webfinger";
    private const string InstanceV2Path = "/api/v2/instance";
    private const string InstanceV1Path = "/api/v1/instance";
    private const string NodeInfo21Schema = "nodeinfo.diaspora.software/ns/schema/2.1";
    private const string HostMetaAccept = "application/xrd+xml, application/json;q=0.5";
    private const string NodeInfo20Schema = "nodeinfo.diaspora.software/ns/schema/2.0";

    private readonly MastodonClientOptions options;
    private readonly ILogger logger;

    /// <summary>Initializes the detector.</summary>
    /// <param name="options">
    /// The options (the <see cref="HttpClient"/>, the <c>User-Agent</c>, the timeout, the logger),
    /// or <see langword="null"/> for the defaults. <see cref="MastodonClientOptions.Server"/> is
    /// not read.
    /// </param>
    public ServerDetector(MastodonClientOptions? options = null) {
        this.options = options ?? new();
        logger = this.options.LoggerFactory?.CreateLogger<ServerDetector>() ?? NullLogger<ServerDetector>.Instance;
    }

    /// <summary>Finds the server behind an address the user typed.</summary>
    /// <param name="address">
    /// A domain (<c>example.com</c>), an address (<c>https://example.com/@alice</c>; only its
    /// scheme, host and port count), or a handle (<c>@alice@example.com</c> or
    /// <c>alice@example.com</c>).
    /// </param>
    /// <param name="cancellationToken">Cancels the detection.</param>
    /// <returns>The server.</returns>
    /// <exception cref="ArgumentException"><paramref name="address"/> is empty or not an address.</exception>
    /// <exception cref="MastodonApiNotSupportedException">
    /// The server names its software in NodeInfo, but serves no Mastodon API (Misskey, say): its
    /// instance document is not found, or is not one.
    /// </exception>
    /// <exception cref="MastodonException">
    /// Nothing answered at all, or the instance document failed in a way that may pass (a timeout, a
    /// server error, a rate limit; <see cref="MastodonException.IsTransient"/> is true): the last
    /// failure, such as a <see cref="MastodonConnectionException"/> or a
    /// <see cref="MastodonNotFoundException"/>.
    /// </exception>
    public async Task<ServerInfo> DetectAsync(string address, CancellationToken cancellationToken = default) {
        var (typedHost, handle) = ParseAddress(address);
        var http = new MastodonHttp(typedHost, accessToken: null, options);

        LogDetecting(typedHost.Authority);

        var nodeInfo = await TryGetNodeInfoAsync(http, typedHost, cancellationToken).ConfigureAwait(false);
        var candidateHost = KeepHttps(nodeInfo?.Host, typedHost);

        if (nodeInfo is null) {
            var discovered = handle is not null
                ? await TryWebFingerAsync(http, typedHost, handle, cancellationToken).ConfigureAwait(false)
                : null;
            discovered ??= await TryHostMetaAsync(http, typedHost, cancellationToken).ConfigureAwait(false);
            discovered = KeepHttps(discovered, typedHost);

            if (discovered is not null && discovered != typedHost) {
                LogDiscovered(typedHost.Authority, discovered.Authority);
                candidateHost = discovered;
                nodeInfo = await TryGetNodeInfoAsync(http, discovered, cancellationToken).ConfigureAwait(false);

                if (nodeInfo is not null) {
                    candidateHost = KeepHttps(nodeInfo.Value.Host, typedHost);
                }
            }
        }

        Exception? lastFailure = null;
        (Instance Instance, Uri Host)? instance = null;

        foreach (var host in new[] { candidateHost, typedHost }.OfType<Uri>().Distinct()) {
            var (found, failure) = await TryGetInstanceAsync(http, host, cancellationToken).ConfigureAwait(false);

            // A transient failure on the API host is not replaced by the typed host's 404 (a
            // split-domain server's typed host has no API), so a server that is down for now is
            // not reported as having none.
            if (failure is MastodonException { IsTransient: true } || lastFailure is not MastodonException { IsTransient: true }) {
                lastFailure = failure ?? lastFailure;
            }

            if (found is not null) {
                instance = found;
                break;
            }
        }

        var software = nodeInfo?.Document.Software;

        if (instance is not { } answered) {
            // A timeout, a 5xx or a 429 says the API is down for now, not that there is none: the
            // failure is kept, with its IsTransient and RetryAfter, for the caller to retry.
            if (software is { Name.Length: > 0 } && lastFailure is not MastodonException { IsTransient: true }) {
                throw new MastodonApiNotSupportedException(
                    ServerSoftware.FromName(software.Name), software.Name, software.Version, lastFailure);
            }

            throw lastFailure as MastodonException
                ?? new MastodonConnectionException($"No server answered at {typedHost.Authority}.", lastFailure);
        }

        var info = Describe(software, answered.Instance, answered.Host);
        LogDetected(typedHost.Authority, info.SoftwareName, info.RawVersion, info.ApiBaseUri.Authority);

        return info;
    }

    internal static (Uri Host, string? Handle) ParseAddress(string address) {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);

        var text = address.Trim();
        string? handle = null;

        if (!text.Contains("://", StringComparison.Ordinal)) {
            text = text.TrimStart('@');
            var at = text.LastIndexOf('@');

            if (at > 0) {
                handle = text;
                text = text[(at + 1)..];
            }

            text = "https://" + text;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || string.IsNullOrEmpty(uri.Host)) {
            throw new ArgumentException($"\"{address}\" is not a domain, an address or a handle.", nameof(address));
        }

        return (MastodonClient.NormalizeBaseUri(uri), handle);
    }

    private static ServerInfo Describe(NodeInfoSoftware? software, Instance instance, Uri apiHost) {
        ServerSoftware name;
        string softwareName;
        string rawVersion;

        if (software is { Name.Length: > 0 }) {
            name = ServerSoftware.FromName(software.Name);
            softwareName = software.Name;
            rawVersion = software.Version;
        } else {
            name = NameFromInstance(instance, out var reportedName);
            softwareName = reportedName ?? name.Value;
            rawVersion = instance.Version;
        }

        return new ServerInfo {
            Software = name,
            SoftwareName = softwareName,
            Version = ServerVersion.TryParse(rawVersion, out var version) ? version : null,
            RawVersion = rawVersion,
            MastodonApiVersion = instance.ApiVersions.Mastodon,
            ApiBaseUri = apiHost,
            // GoToSocial's domain is its host, and its handles' domain is account_domain.
            AccountDomain = instance.AccountDomain is { Length: > 0 } accountDomain ? accountDomain
                : instance.Domain.Length > 0 ? instance.Domain
                : apiHost.Authority,
            Instance = instance,
            PostFormats = ReadPostFormats(instance),
        };
    }

    // Without NodeInfo: Akkoma's and Pleroma's "2.7.2 (compatible; Akkoma 3.15.2)" (and Sharkey's
    // "3.0.0 (compatible; Sharkey 2025.4.8; like Akkoma)", named by the name after "compatible;",
    // never by the note), a source_url naming GoToSocial's or Mastodon's repository, or a version
    // that can only be Mastodon's. A version below 1.0 with neither (GoToSocial's 0.20.1) is never
    // taken for Mastodon's.
    private static ServerSoftware NameFromInstance(Instance instance, out string? reportedName) {
        reportedName = null;
        var compatible = CompatiblePattern().Match(instance.Version);

        if (compatible.Success) {
            reportedName = compatible.Groups["name"].Value;

            return ServerSoftware.FromName(reportedName);
        }

        if (Uri.TryCreate(instance.SourceUrl, UriKind.Absolute, out var source)) {
            var repository = source.AbsolutePath.TrimEnd('/').Split('/')[^1];

            if (repository.Equals("gotosocial", StringComparison.OrdinalIgnoreCase)) {
                return ServerSoftware.GoToSocial;
            }

            if (repository.Equals("mastodon", StringComparison.OrdinalIgnoreCase)) {
                return ServerSoftware.Mastodon;
            }
        }

        var isMastodon = instance.ApiVersions.Mastodon is not null
            || (ServerVersion.TryParse(instance.Version, out var version) && version.Major >= 1);

        return isMastodon ? ServerSoftware.Mastodon : ServerSoftware.Unidentified;
    }

    private static IReadOnlyList<StatusContentType> ReadPostFormats(Instance instance) {
        var formats = instance.Configuration.Statuses.SupportedMimeTypes;

        if (formats.Count == 0) {
            formats = instance.Pleroma?.Metadata.PostFormats ?? [];
        }

        return [.. formats.Where(format => format.Length > 0).Select(format => new StatusContentType(format))];
    }

    private async Task<(NodeInfo Document, Uri Host)?> TryGetNodeInfoAsync(
        MastodonHttp http, Uri host, CancellationToken cancellationToken) {
        var links = await TryGetAsync(
                http, new Uri(host, NodeInfoPath), InternalJsonContext.Default.NodeInfoLinks, cancellationToken)
            .ConfigureAwait(false);

        if (links is null) {
            return null;
        }

        var all = links.Value.Value.Links;
        var link = all.FirstOrDefault(link => link.Rel.EndsWith(NodeInfo21Schema, StringComparison.Ordinal))
            ?? all.FirstOrDefault(link => link.Rel.EndsWith(NodeInfo20Schema, StringComparison.Ordinal));

        if (link is null || !Uri.TryCreate(links.Value.FinalUri, link.Href, out var documentUri)
            || (documentUri.Scheme != Uri.UriSchemeHttps && documentUri.Scheme != Uri.UriSchemeHttp)) {
            LogStepFailed("NodeInfo", host.Authority, null);

            return null;
        }

        // An http link from an https host is fetched as https: over plain HTTP, anyone on the
        // network could redirect the request to a host of their own, which would become the API
        // host, and could name the software and its version.
        documentUri = KeepHttps(documentUri, host);

        var document = await TryGetAsync(http, documentUri, InternalJsonContext.Default.NodeInfo, cancellationToken)
            .ConfigureAwait(false);

        return document is { } found ? (found.Value, MastodonClient.NormalizeBaseUri(found.FinalUri)) : null;
    }

    private async Task<Uri?> TryWebFingerAsync(
        MastodonHttp http, Uri host, string handle, CancellationToken cancellationToken) {
        var query = new QueryBuilder().Add("resource", "acct:" + handle);
        var result = await TryGetAsync(
                http, new Uri(host, $"{WebFingerPath}?{query}"), InternalJsonContext.Default.WebFingerResult,
                cancellationToken)
            .ConfigureAwait(false);

        var self = result?.Value.Links.FirstOrDefault(link => link.Rel == "self" && link.Href is not null)?.Href;

        return HostOf(self);
    }

    private async Task<Uri?> TryHostMetaAsync(MastodonHttp http, Uri host, CancellationToken cancellationToken) {
        try {
            var (text, _) = await http
                .GetTextAsync(new Uri(host, HostMetaPath), HostMetaAccept, cancellationToken)
                .ConfigureAwait(false);

            return HostOf(HostMeta.Parse(text)?.LrddTemplate);
        } catch (MastodonException exception) {
            LogStepFailed("host-meta", host.Authority, exception);

            return null;
        }
    }

    private async Task<((Instance Instance, Uri Host)? Found, Exception? Failure)> TryGetInstanceAsync(
        MastodonHttp http, Uri host, CancellationToken cancellationToken) {
        try {
            var (instance, finalUri) = await http
                .GetWithFinalUriAsync(
                    new Uri(host, InstanceV2Path), MastodonJsonContext.Default.Instance, cancellationToken)
                .ConfigureAwait(false);

            return ((instance, KeepHttps(MastodonClient.NormalizeBaseUri(finalUri), host)), null);
        } catch (MastodonException exception) {
            LogStepFailed("The instance document v2", host.Authority, exception);
        }

        try {
            var (legacy, finalUri) = await http
                .GetWithFinalUriAsync(
                    new Uri(host, InstanceV1Path), MastodonJsonContext.Default.LegacyInstance, cancellationToken)
                .ConfigureAwait(false);

            return ((legacy.ToInstance(), KeepHttps(MastodonClient.NormalizeBaseUri(finalUri), host)), null);
        } catch (MastodonException exception) {
            LogStepFailed("The instance document v1", host.Authority, exception);

            return (null, exception);
        }
    }

    private async Task<(T Value, Uri FinalUri)?> TryGetAsync<T>(
        MastodonHttp http, Uri uri, JsonTypeInfo<T> type, CancellationToken cancellationToken) {
        try {
            return await http.GetWithFinalUriAsync(uri, type, cancellationToken).ConfigureAwait(false);
        } catch (MastodonException exception) {
            LogStepFailed(uri.AbsolutePath, uri.Authority, exception);

            return null;
        }
    }

    // An address found in a link or after a redirect, never plain HTTP when the user asked for
    // HTTPS: an http link (a proxy that writes http:// into its links) is taken as https on the
    // same host, so that the NodeInfo document, the sign-in, its secrets and the token never go
    // over plain HTTP.
    [return: NotNullIfNotNull(nameof(found))]
    private static Uri? KeepHttps(Uri? found, Uri asked) =>
        found is not null && found.Scheme == Uri.UriSchemeHttp && asked.Scheme == Uri.UriSchemeHttps
            ? new UriBuilder(found) { Scheme = Uri.UriSchemeHttps, Port = found.IsDefaultPort ? -1 : found.Port }.Uri
            : found;

    // The scheme, host and port of an address or an address template ({uri} in it is not part of
    // the host); null when there is none.
    private static Uri? HostOf(string? address) {
        if (string.IsNullOrEmpty(address)) {
            return null;
        }

        var query = address.IndexOf('?', StringComparison.Ordinal);
        var withoutTemplate = query >= 0 ? address[..query] : address;

        return Uri.TryCreate(withoutTemplate, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            && !string.IsNullOrEmpty(uri.Host)
                ? MastodonClient.NormalizeBaseUri(uri)
                : null;
    }

    [GeneratedRegex(@"\(compatible;\s*(?<name>[^\s;)]+)", RegexOptions.CultureInvariant)]
    private static partial Regex CompatiblePattern();

    [LoggerMessage(Level = LogLevel.Debug, Message = "Detecting the server at {Host}")]
    private partial void LogDetecting(string host);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Host} points to {Discovered}")]
    private partial void LogDiscovered(string host, string discovered);

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Step} failed on {Host}")]
    private partial void LogStepFailed(string step, string host, Exception? exception);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "{Host} runs {Software} {Version}, with its API on {ApiHost}")]
    private partial void LogDetected(string host, string software, string version, string apiHost);
}
