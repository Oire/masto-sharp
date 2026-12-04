using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Why the signed-in user's account cannot use the API yet, as <see cref="AccountState.ErrorCode"/>
/// gives it. Mastodon 5.0 (<see cref="Servers.ServerFeature.AccountState"/>). An open set: Mastodon
/// may add reasons, and a value the library does not know is kept as the server sent it, and
/// round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>pending_approval</c>, or <see langword="null"/> when the server sent
/// none (the account is usable).
/// </param>
[JsonConverter(typeof(OpenEnumConverter<AccountStateErrorCode>))]
public readonly record struct AccountStateErrorCode(string? Value): IOpenEnum<AccountStateErrorCode> {
    /// <summary>The user has not confirmed their e-mail address yet.</summary>
    public static AccountStateErrorCode PendingConfirmation { get; } = new("pending_confirmation");

    /// <summary>The server's moderators have not approved the account yet.</summary>
    public static AccountStateErrorCode PendingApproval { get; } = new("pending_approval");

    /// <summary>The account was deleted.</summary>
    public static AccountStateErrorCode AccountDeleted { get; } = new("account_deleted");

    /// <summary>The account is suspended.</summary>
    public static AccountStateErrorCode AccountSuspended { get; } = new("account_suspended");

    /// <summary>The account is a memorial for someone who has died.</summary>
    public static AccountStateErrorCode Memorial { get; } = new("memorial");

    /// <summary>The server's moderators turned off signing in to the account.</summary>
    public static AccountStateErrorCode LoginDisabled { get; } = new("login_disabled");

    /// <summary>The user must set up two-factor authentication first (<c>2fa_required</c>).</summary>
    public static AccountStateErrorCode TwoFactorRequired { get; } = new("2fa_required");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AccountStateErrorCode IOpenEnum<AccountStateErrorCode>.FromValue(string value) => new(value);
}
