using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The permissions of the accounts an admin account list reads (<c>permissions</c>), for
/// <see cref="AdminAccountParameters.Permissions"/>. An open set: a value the library does not know
/// is sent as given.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminAccountPermissions>))]
public readonly record struct AdminAccountPermissions(string? Value): IOpenEnum<AdminAccountPermissions> {
    /// <summary>Staff: the accounts whose role lets them handle reports (<c>staff</c>).</summary>
    public static AdminAccountPermissions Staff { get; } = new("staff");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminAccountPermissions IOpenEnum<AdminAccountPermissions>.FromValue(string value) => new(value);
}
