using System.Text;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Push;

/// <summary>
/// What a Web Push from the server says, once <see cref="WebPushDecryptor"/> has decrypted it: a
/// notification's ID and type, and a title and body ready to show. <see cref="ToString"/> leaves
/// the access token out.
/// </summary>
/// <remarks>
/// A push carries only this summary. For the whole notification, fetch it by
/// <see cref="NotificationId"/> with the account's client (<see cref="Api.NotificationsApi.GetByIdAsync"/>).
/// </remarks>
public sealed record PushNotification {
    /// <summary>
    /// Gets the notification's ID: a string, though Mastodon sends a number, which it is read from.
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string NotificationId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets what the notification is about, such as <see cref="NotificationType.Mention"/>.</summary>
    public NotificationType NotificationType { get; init; }

    /// <summary>Gets a title for the notification, plain text in the user's language.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the notification's text, plain text cut to about 140 characters: the post's text or
    /// content warning, or the account's bio.
    /// </summary>
    public string Body { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the avatar of the account that caused the notification, or
    /// <see langword="null"/> when the server sent none.
    /// </summary>
    public string? Icon { get; init; }

    /// <summary>
    /// Gets the user's language on the server, such as <c>en</c>, in which the title is written,
    /// or <see langword="null"/> when the server sent none.
    /// </summary>
    public string? PreferredLocale { get; init; }

    /// <summary>
    /// Gets the access token the subscription was made with, so that a receiver serving several
    /// accounts knows which one the push is for. Treat it as a password: compare it with the
    /// tokens the receiver holds, and never log or show it.
    /// </summary>
    public string AccessToken { get; init => field = value ?? string.Empty; } = string.Empty;

    // The access token stays out of ToString, so it never reaches a log.
    private bool PrintMembers(StringBuilder builder) {
        builder.Append($"{nameof(NotificationId)} = {NotificationId}, {nameof(NotificationType)} = {NotificationType}, ");
        builder.Append($"{nameof(Title)} = {Title}, {nameof(Body)} = {Body}, {nameof(Icon)} = {Icon}, ");
        builder.Append($"{nameof(PreferredLocale)} = {PreferredLocale}");

        return true;
    }
}
