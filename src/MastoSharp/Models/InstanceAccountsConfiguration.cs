namespace Oire.MastoSharp.Models;

/// <summary>A server's limits on accounts (<see cref="InstanceConfiguration.Accounts"/>).</summary>
public sealed record InstanceAccountsConfiguration {
    /// <summary>Gets the longest display name allowed. Mastodon 4.6.</summary>
    public int? MaxDisplayNameLength { get; init; }

    /// <summary>Gets the longest bio allowed. Mastodon 4.6.</summary>
    public int? MaxNoteLength { get; init; }

    /// <summary>Gets the longest description of an avatar allowed. Mastodon 4.6.</summary>
    public int? MaxAvatarDescriptionLength { get; init; }

    /// <summary>Gets the longest description of a header image allowed. Mastodon 4.6.</summary>
    public int? MaxHeaderDescriptionLength { get; init; }

    /// <summary>Gets how many hashtags an account may feature.</summary>
    public int? MaxFeaturedTags { get; init; }

    /// <summary>Gets how many posts an account may pin. Mastodon 4.3.</summary>
    public int? MaxPinnedStatuses { get; init; }

    /// <summary>Gets how many profile fields an account may have. Mastodon 4.6.</summary>
    public int? MaxProfileFields { get; init; }

    /// <summary>Gets the longest profile field name allowed, in characters. Mastodon 4.6.</summary>
    public int? ProfileFieldNameLimit { get; init; }

    /// <summary>Gets the longest profile field value allowed, in characters. Mastodon 4.6.</summary>
    public int? ProfileFieldValueLimit { get; init; }
}
