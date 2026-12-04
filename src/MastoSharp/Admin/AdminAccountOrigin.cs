using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Where the accounts an admin account list reads are from (<c>origin</c>), for
/// <see cref="AdminAccountParameters.Origin"/>. An open set: a value the library does not know is
/// sent as given.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminAccountOrigin>))]
public readonly record struct AdminAccountOrigin(string? Value): IOpenEnum<AdminAccountOrigin> {
    /// <summary>Accounts on this server (<c>local</c>).</summary>
    public static AdminAccountOrigin Local { get; } = new("local");

    /// <summary>Accounts on other servers (<c>remote</c>).</summary>
    public static AdminAccountOrigin Remote { get; } = new("remote");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminAccountOrigin IOpenEnum<AdminAccountOrigin>.FromValue(string value) => new(value);
}
