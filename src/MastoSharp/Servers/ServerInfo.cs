using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Servers;

/// <summary>
/// The server behind an address, as <see cref="ServerDetector"/> found it: the software it runs
/// and its version, the host that serves the API, the domain in its handles, its instance document
/// and the post formats it accepts. <see cref="ServerFeatures"/> answers what it supports. It
/// serializes through <see cref="Json.MastodonJsonContext"/>, so an app can keep it and give it to
/// <see cref="MastodonClientOptions.Server"/> later instead of detecting again.
/// </summary>
public sealed record ServerInfo {
    /// <summary>
    /// Gets the software the server runs, or <see cref="ServerSoftware.Unidentified"/> when it
    /// answered Mastodon's API without saying.
    /// </summary>
    public ServerSoftware Software { get; init; }

    /// <summary>
    /// Gets the software's name as the server reported it (NodeInfo's <c>software.name</c>, or the
    /// name in the instance document's version), or <see cref="Software"/>'s name when the library
    /// named it from other signs.
    /// </summary>
    public string SoftwareName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the version, parsed, or <see langword="null"/> when the server reported none that parses.
    /// </summary>
    public ServerVersion? Version { get; init; }

    /// <summary>Gets the version as the server reported it, or an empty string when it reported none.</summary>
    public string RawVersion { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the version of Mastodon's API the server implements (the instance document's
    /// <c>api_versions.mastodon</c>, Mastodon 4.3), or <see langword="null"/> when it sent none.
    /// </summary>
    public int? MastodonApiVersion { get; init; }

    /// <summary>
    /// Gets the address of the host that serves the API, for <see cref="MastodonClient"/> and
    /// <see cref="Auth.MastodonAuthorization"/>. On a split-domain server it differs from the domain
    /// the user typed.
    /// </summary>
    public required Uri ApiBaseUri { get; init; }

    /// <summary>
    /// Gets the domain in the server's handles (<c>@alice@example.com</c>), from the instance
    /// document, which can differ from <see cref="ApiBaseUri"/>'s host.
    /// </summary>
    public string AccountDomain { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the server's instance document (v2, or v1 mapped into it), or <see langword="null"/>
    /// when the <see cref="ServerInfo"/> was made without one.
    /// </summary>
    public Instance? Instance { get; init; }

    /// <summary>
    /// Gets the post formats the server accepts (<see cref="ServerFeature.PostFormats"/>), from the
    /// instance document's <c>configuration.statuses.supported_mime_types</c> (glitch-soc,
    /// GoToSocial and others) or <c>pleroma.metadata.post_formats</c> (Akkoma, Pleroma). Empty when
    /// the server sends neither, which means plain text only.
    /// </summary>
    public IReadOnlyList<StatusContentType> PostFormats { get; init => field = value ?? []; } = [];
}
