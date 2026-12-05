using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The parameters a scheduled status is to be posted with (<see cref="ScheduledStatus.Params"/>),
/// as the server keeps them. A value the post did not set is null, and the server's default
/// applies when the status is posted.
/// </summary>
public sealed record ScheduledStatusParams {
    /// <summary>Gets the status's text, or an empty string when it has none (media alone).</summary>
    public string Text { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the poll, or <see langword="null"/> when there is none.</summary>
    public ScheduledStatusParamsPoll? Poll { get; init; }

    /// <summary>Gets the IDs of the media to be attached. Empty when there is none.</summary>
    public IReadOnlyList<string> MediaIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets whether the media is to be marked sensitive, or <see langword="null"/> when the post
    /// did not say.
    /// </summary>
    [JsonConverter(typeof(FlexibleBooleanConverter))]
    public bool? Sensitive { get; init; }

    /// <summary>Gets the content warning, or <see langword="null"/> when there is none.</summary>
    public string? SpoilerText { get; init; }

    /// <summary>
    /// Gets who will see the status, or the default (a null value) for the user's default
    /// visibility.
    /// </summary>
    public StatusVisibility Visibility { get; init; }

    /// <summary>
    /// Gets the ID of the status this one replies to, or <see langword="null"/> when it is not a
    /// reply. Mastodon sends it as a number; it reads as a string, like every ID.
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string? InReplyToId { get; init; }

    /// <summary>
    /// Gets the status's language (an ISO 639 code), or <see langword="null"/> when the post did
    /// not set one.
    /// </summary>
    public string? Language { get; init; }

    /// <summary>
    /// Gets the idempotency key the status was posted with, or <see langword="null"/> when there
    /// was none.
    /// </summary>
    public string? Idempotency { get; init; }

    /// <summary>
    /// Gets the ID of the status this one quotes, or <see langword="null"/> when it quotes none.
    /// Mastodon 4.5 (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string? QuotedStatusId { get; init; }

    /// <summary>
    /// Gets who will be allowed to quote the status, or the default (a null value) when the
    /// server did not say. Mastodon 4.5 (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    public QuoteApprovalPolicy QuoteApprovalPolicy { get; init; }
}
