using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// How an approval policy applies to the user making the request, in
/// <see cref="QuoteApproval.CurrentUser"/> and <see cref="FeatureApproval.CurrentUser"/>. An
/// open set: a value the library does not know is kept as the server sent it, and round-trips;
/// treat it as <see cref="Denied"/>.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>automatic</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<ApprovalOutcome>))]
public readonly record struct ApprovalOutcome(string? Value): IOpenEnum<ApprovalOutcome> {
    /// <summary>The user is expected to be allowed, and accepted without review.</summary>
    public static ApprovalOutcome Automatic { get; } = new("automatic");

    /// <summary>The user is expected to be allowed, after the author reviews the request.</summary>
    public static ApprovalOutcome Manual { get; } = new("manual");

    /// <summary>The user is not expected to be allowed; the server refuses an attempt.</summary>
    public static ApprovalOutcome Denied { get; } = new("denied");

    /// <summary>
    /// The user is outside the policies Mastodon supports, and other policies apply that it does
    /// not; treat it as <see cref="Denied"/>.
    /// </summary>
    public static ApprovalOutcome Unknown { get; } = new("unknown");

    /// <summary>
    /// The account has no policy, most likely a remote account on a server without one; treat it
    /// as <see cref="Denied"/>. Sent in <see cref="FeatureApproval"/> only.
    /// </summary>
    public static ApprovalOutcome Missing { get; } = new("missing");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static ApprovalOutcome IOpenEnum<ApprovalOutcome>.FromValue(string value) => new(value);
}
