namespace Oire.MastoSharp.Models;

/// <summary>
/// Text the server wrote for a notification of a type the client does not support, so it can
/// still show something. The server sends it only to a request that lists the types the client
/// supports (<c>SupportedTypes</c>), and only for a type outside that list. Mastodon 4.6
/// (<see cref="Servers.ServerFeature.NotificationSupportedTypes"/>).
/// </summary>
/// <remarks>
/// Each text is HTML in the request's language, as the server sent it: untrusted, for the caller
/// to sanitize.
/// </remarks>
public sealed record NotificationFallback {
    /// <summary>Gets the title, such as "Alice added you to a collection", as HTML.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets a summary, such as a note that the app does not support the notification yet, as
    /// HTML; or <see langword="null"/> when there is none.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    /// Gets the details, to show when the user opens the notification, as HTML; or
    /// <see langword="null"/> when there are none.
    /// </summary>
    public string? Details { get; init; }
}
