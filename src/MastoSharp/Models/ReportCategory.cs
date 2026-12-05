using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Why a report was filed. An open set: a category the library does not know is kept as the
/// server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<ReportCategory>))]
public readonly record struct ReportCategory(string? Value): IOpenEnum<ReportCategory> {
    /// <summary>Unwanted or repetitive content (<c>spam</c>).</summary>
    public static ReportCategory Spam { get; } = new("spam");

    /// <summary>Illegal content (<c>legal</c>). Mastodon 4.2.</summary>
    public static ReportCategory Legal { get; } = new("legal");

    /// <summary>
    /// A violation of one or more of the server's rules (<c>violation</c>), which the report's
    /// rule IDs name.
    /// </summary>
    public static ReportCategory Violation { get; } = new("violation");

    /// <summary>Some other reason (<c>other</c>).</summary>
    public static ReportCategory Other { get; } = new("other");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static ReportCategory IOpenEnum<ReportCategory>.FromValue(string value) => new(value);
}
