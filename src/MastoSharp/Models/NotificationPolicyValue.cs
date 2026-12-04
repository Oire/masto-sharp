using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// What the notification policy does with one kind of notification (<see cref="NotificationPolicy"/>).
/// Mastodon 4.3 (<see cref="Servers.ServerFeature.NotificationPolicy"/>). An open set: a value the
/// library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>filter</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<NotificationPolicyValue>))]
public readonly record struct NotificationPolicyValue(string? Value): IOpenEnum<NotificationPolicyValue> {
    /// <summary>The notification is shown as any other.</summary>
    public static NotificationPolicyValue Accept { get; } = new("accept");

    /// <summary>
    /// The notification is filtered: kept out of the notifications, and held in a
    /// <see cref="NotificationRequest"/> from its account until the user accepts or dismisses it.
    /// </summary>
    public static NotificationPolicyValue Filter { get; } = new("filter");

    /// <summary>
    /// The notification is not created at all; what caused it (a mention, a follow) still happens.
    /// </summary>
    public static NotificationPolicyValue Drop { get; } = new("drop");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static NotificationPolicyValue IOpenEnum<NotificationPolicyValue>.FromValue(string value) => new(value);
}
