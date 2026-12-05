using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// What a moderator does to an account through <see cref="AdminAccountsApi.ActAsync"/>
/// (<c>type</c>). An open set: a value the library does not know is sent as given, and round-trips.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminAccountAction>))]
public readonly record struct AdminAccountAction(string? Value): IOpenEnum<AdminAccountAction> {
    /// <summary>
    /// No action (<c>none</c>): a warning alone, with <see cref="AdminAccountActionParameters.Text"/>
    /// or a warning preset, which still resolves the account's open reports.
    /// </summary>
    public static AdminAccountAction None { get; } = new("none");

    /// <summary>Marks every post of the account as sensitive (<c>sensitive</c>). Mastodon 3.3.</summary>
    public static AdminAccountAction Sensitive { get; } = new("sensitive");

    /// <summary>Disables the local account's login (<c>disable</c>).</summary>
    public static AdminAccountAction Disable { get; } = new("disable");

    /// <summary>
    /// Limits the account (<c>silence</c>): its posts are hidden from those who do not follow it.
    /// </summary>
    public static AdminAccountAction Silence { get; } = new("silence");

    /// <summary>Suspends the account (<c>suspend</c>), and later deletes its data.</summary>
    public static AdminAccountAction Suspend { get; } = new("suspend");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminAccountAction IOpenEnum<AdminAccountAction>.FromValue(string value) => new(value);
}
