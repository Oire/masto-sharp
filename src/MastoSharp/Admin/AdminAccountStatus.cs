using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The state of the accounts an admin account list reads (<c>status</c>), for
/// <see cref="AdminAccountParameters.Status"/>. An open set: a value the library does not know is
/// sent as given.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminAccountStatus>))]
public readonly record struct AdminAccountStatus(string? Value): IOpenEnum<AdminAccountStatus> {
    /// <summary>Accounts in good standing (<c>active</c>).</summary>
    public static AdminAccountStatus Active { get; } = new("active");

    /// <summary>Sign-ups waiting for a moderator's approval (<c>pending</c>).</summary>
    public static AdminAccountStatus Pending { get; } = new("pending");

    /// <summary>Local accounts whose login is disabled (<c>disabled</c>).</summary>
    public static AdminAccountStatus Disabled { get; } = new("disabled");

    /// <summary>Limited accounts (<c>silenced</c>).</summary>
    public static AdminAccountStatus Silenced { get; } = new("silenced");

    /// <summary>Suspended accounts (<c>suspended</c>).</summary>
    public static AdminAccountStatus Suspended { get; } = new("suspended");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminAccountStatus IOpenEnum<AdminAccountStatus>.FromValue(string value) => new(value);
}
