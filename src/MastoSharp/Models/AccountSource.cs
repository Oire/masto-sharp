namespace Oire.MastoSharp.Models;

/// <summary>
/// The signed-in user's own profile as they wrote it, and their posting defaults: what a profile
/// editor starts from (<see cref="CredentialAccount.Source"/>).
/// </summary>
public sealed record AccountSource {
    /// <summary>Gets the bio as plain text, not HTML.</summary>
    public string Note { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the profile's fields as written, their values plain text. Empty when there are none.
    /// </summary>
    public IReadOnlyList<AccountField> Fields { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the default visibility of new statuses; its <see cref="StatusVisibility.Value"/> is
    /// <see langword="null"/> when the server sent none.
    /// </summary>
    public StatusVisibility Privacy { get; init; }

    /// <summary>Gets whether new statuses are marked sensitive by default.</summary>
    public bool Sensitive { get; init; }

    /// <summary>
    /// Gets whether new statuses start with a content warning field, or <see langword="null"/>
    /// when the server did not say (before Mastodon 5.0).
    /// </summary>
    public bool? SpoilerField { get; init; }

    /// <summary>
    /// Gets the default language of new statuses, as an ISO 639-1 code, or an empty string when
    /// there is none.
    /// </summary>
    public string Language { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets how many follow requests wait for the user's answer.</summary>
    public int FollowRequestsCount { get; init; }

    /// <summary>
    /// Gets whether the user hides who they follow and who follows them, or
    /// <see langword="null"/> when the server did not say.
    /// </summary>
    public bool? HideCollections { get; init; }

    /// <summary>
    /// Gets whether the user opted into discovery, such as the profile directory, or
    /// <see langword="null"/> when the server did not say.
    /// </summary>
    public bool? Discoverable { get; init; }

    /// <summary>
    /// Gets whether the user's public posts may be searched by anyone, or <see langword="null"/>
    /// when the server did not say (before Mastodon 4.3).
    /// </summary>
    public bool? Indexable { get; init; }

    /// <summary>
    /// Gets the websites allowed to credit the user as an author. Empty when there are none.
    /// Mastodon 4.4.
    /// </summary>
    public IReadOnlyList<string> AttributionDomains { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets who may quote new statuses by default; its <see cref="QuoteApprovalPolicy.Value"/> is
    /// <see langword="null"/> when the server sent none (before Mastodon 4.5,
    /// <see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    public QuoteApprovalPolicy QuotePolicy { get; init; }
}
