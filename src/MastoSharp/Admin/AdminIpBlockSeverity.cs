using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// What an IP block does to the addresses it covers (<see cref="AdminIpBlock.Severity"/>). An open
/// set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminIpBlockSeverity>))]
public readonly record struct AdminIpBlockSeverity(string? Value): IOpenEnum<AdminIpBlockSeverity> {
    /// <summary>A sign-up from the range waits for a moderator's approval (<c>sign_up_requires_approval</c>).</summary>
    public static AdminIpBlockSeverity SignUpRequiresApproval { get; } = new("sign_up_requires_approval");

    /// <summary>A sign-up from the range is refused (<c>sign_up_block</c>).</summary>
    public static AdminIpBlockSeverity SignUpBlock { get; } = new("sign_up_block");

    /// <summary>Everything from the range is refused, signed in or not (<c>no_access</c>).</summary>
    public static AdminIpBlockSeverity NoAccess { get; } = new("no_access");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminIpBlockSeverity IOpenEnum<AdminIpBlockSeverity>.FromValue(string value) => new(value);
}
