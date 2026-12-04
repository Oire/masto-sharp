using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// What a moderator did to the user's account, in an <see cref="AccountWarning"/>. An open set:
/// an action the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<AccountWarningAction>))]
public readonly record struct AccountWarningAction(string? Value): IOpenEnum<AccountWarningAction> {
    /// <summary>No action: a warning alone (<c>none</c>).</summary>
    public static AccountWarningAction None { get; } = new("none");

    /// <summary>The account was disabled (<c>disable</c>).</summary>
    public static AccountWarningAction Disable { get; } = new("disable");

    /// <summary>
    /// Some of the account's posts were marked sensitive (<c>mark_statuses_as_sensitive</c>): the
    /// ones the warning names.
    /// </summary>
    public static AccountWarningAction MarkStatusesAsSensitive { get; } = new("mark_statuses_as_sensitive");

    /// <summary>
    /// Some of the account's posts were deleted (<c>delete_statuses</c>): the ones the warning
    /// names, which can no longer be read.
    /// </summary>
    public static AccountWarningAction DeleteStatuses { get; } = new("delete_statuses");

    /// <summary>All of the account's posts are marked sensitive (<c>sensitive</c>).</summary>
    public static AccountWarningAction Sensitive { get; } = new("sensitive");

    /// <summary>The account was limited (<c>silence</c>).</summary>
    public static AccountWarningAction Silence { get; } = new("silence");

    /// <summary>The account was suspended (<c>suspend</c>).</summary>
    public static AccountWarningAction Suspend { get; } = new("suspend");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AccountWarningAction IOpenEnum<AccountWarningAction>.FromValue(string value) => new(value);
}
