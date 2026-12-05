using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Who may quote a status, as the author sets it when posting (<c>quote_approval_policy</c>) or
/// as the default for new statuses. Mastodon 4.5 (<see cref="Servers.ServerFeature.QuotesWrite"/>).
/// An open set: a value the library does not know is kept as the server sent it, and
/// round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>public</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<QuoteApprovalPolicy>))]
public readonly record struct QuoteApprovalPolicy(string? Value): IOpenEnum<QuoteApprovalPolicy> {
    /// <summary>Anyone may quote the status.</summary>
    public static QuoteApprovalPolicy Public { get; } = new("public");

    /// <summary>Only the author's followers may quote the status.</summary>
    public static QuoteApprovalPolicy Followers { get; } = new("followers");

    /// <summary>Nobody but the author may quote the status.</summary>
    public static QuoteApprovalPolicy Nobody { get; } = new("nobody");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static QuoteApprovalPolicy IOpenEnum<QuoteApprovalPolicy>.FromValue(string value) => new(value);
}
