using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A group of accounts an approval policy covers, in <see cref="QuoteApproval"/> (who may quote a
/// status) and <see cref="FeatureApproval"/> (who may feature an account in a collection). An
/// open set: a value the library does not know is kept as the server sent it, and round-trips;
/// Mastodon's documentation asks that it be treated as <see cref="UnsupportedPolicy"/>.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>followers</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<ApprovalAudience>))]
public readonly record struct ApprovalAudience(string? Value): IOpenEnum<ApprovalAudience> {
    /// <summary>Anyone.</summary>
    public static ApprovalAudience Public { get; } = new("public");

    /// <summary>The account's followers.</summary>
    public static ApprovalAudience Followers { get; } = new("followers");

    /// <summary>The accounts the account follows.</summary>
    public static ApprovalAudience Following { get; } = new("following");

    /// <summary>
    /// A policy Mastodon does not support, under which some accounts outside the groups above may
    /// be covered.
    /// </summary>
    public static ApprovalAudience UnsupportedPolicy { get; } = new("unsupported_policy");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static ApprovalAudience IOpenEnum<ApprovalAudience>.FromValue(string value) => new(value);
}
