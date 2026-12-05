using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The preferences the user set in their account settings, for every client to follow
/// (<see cref="Api.AccountsApi.GetPreferencesAsync"/>). Mastodon 2.8. The posting defaults are
/// changed through <see cref="Api.AccountsApi.UpdateCredentialsAsync"/>; the reading preferences
/// only in the server's web settings.
/// </summary>
public sealed record UserPreferences {
    /// <summary>
    /// Gets the default visibility of new statuses (<c>posting:default:visibility</c>); its
    /// <see cref="StatusVisibility.Value"/> is <see langword="null"/> when the server sent none.
    /// </summary>
    [JsonPropertyName("posting:default:visibility")]
    public StatusVisibility DefaultVisibility { get; init; }

    /// <summary>
    /// Gets whether new statuses are marked sensitive by default (<c>posting:default:sensitive</c>).
    /// </summary>
    [JsonPropertyName("posting:default:sensitive")]
    public bool DefaultSensitive { get; init; }

    /// <summary>
    /// Gets the default language of new statuses, an ISO 639-1 code
    /// (<c>posting:default:language</c>), or <see langword="null"/> when the user has not chosen
    /// one.
    /// </summary>
    [JsonPropertyName("posting:default:language")]
    public string? DefaultLanguage { get; init; }

    /// <summary>
    /// Gets who may quote new statuses by default (<c>posting:default:quote_policy</c>); its
    /// <see cref="QuoteApprovalPolicy.Value"/> is <see langword="null"/> when the server sent
    /// none (before Mastodon 4.5, <see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    [JsonPropertyName("posting:default:quote_policy")]
    public QuoteApprovalPolicy DefaultQuotePolicy { get; init; }

    /// <summary>
    /// Gets whether new statuses start with a content warning field
    /// (<c>posting:default:spoiler_field</c>), or <see langword="null"/> when the server did not
    /// say (before Mastodon 5.0).
    /// </summary>
    [JsonPropertyName("posting:default:spoiler_field")]
    public bool? DefaultSpoilerField { get; init; }

    /// <summary>
    /// Gets how the user wants media shown (<c>reading:expand:media</c>); its
    /// <see cref="MediaDisplay.Value"/> is <see langword="null"/> when the server sent none.
    /// </summary>
    [JsonPropertyName("reading:expand:media")]
    public MediaDisplay ExpandMedia { get; init; }

    /// <summary>
    /// Gets whether statuses with a content warning are shown expanded (<c>reading:expand:spoilers</c>).
    /// </summary>
    [JsonPropertyName("reading:expand:spoilers")]
    public bool ExpandSpoilers { get; init; }

    /// <summary>
    /// Gets whether animated avatars and emoji play on their own (<c>reading:autoplay:gifs</c>),
    /// or <see langword="null"/> when the server did not say (before Mastodon 4.1).
    /// </summary>
    [JsonPropertyName("reading:autoplay:gifs")]
    public bool? AutoplayGifs { get; init; }
}
