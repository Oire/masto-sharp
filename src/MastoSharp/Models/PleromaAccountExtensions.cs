namespace Oire.MastoSharp.Models;

/// <summary>
/// The <c>pleroma</c> object Akkoma and Pleroma put on an account, as the wire has it, for
/// <see cref="Account"/> to read its fields into public properties of its own. It is written back
/// as it was read, so an account round-trips; the members it does not hold are ignored, as unknown
/// members are everywhere.
/// </summary>
internal sealed record PleromaAccountExtensions {
    /// <summary>Gets whether the account is one of the server's administrators.</summary>
    public bool? IsAdmin { get; init; }

    /// <summary>Gets whether the account is one of the server's moderators.</summary>
    public bool? IsModerator { get; init; }

    /// <summary>Gets the address of the profile's background image.</summary>
    public string? BackgroundImage { get; init; }

    /// <summary>Gets whether the account accepts chat messages.</summary>
    public bool? AcceptsChatMessages { get; init; }

    /// <summary>Gets the address of the favicon of the account's server.</summary>
    public string? Favicon { get; init; }

    /// <summary>Gets how many of the user's private conversations are unread (the owner only).</summary>
    public int? UnreadConversationCount { get; init; }

    /// <summary>Gets how many of the user's notifications are unread (the owner only).</summary>
    public int? UnreadNotificationsCount { get; init; }
}
