using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// How strongly a server blocks another (<see cref="DomainBlock.Severity"/>,
/// <see cref="Admin.AdminDomainBlock.Severity"/>). An open set: a value
/// the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>suspend</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<DomainBlockSeverity>))]
public readonly record struct DomainBlockSeverity(string? Value): IOpenEnum<DomainBlockSeverity> {
    /// <summary>
    /// <c>silence</c>: The blocked server's accounts are hidden from timelines, threads and notifications, unless the
    /// user follows them.
    /// </summary>
    public static DomainBlockSeverity Silence { get; } = new("silence");

    /// <summary><c>suspend</c>: Everything from the blocked server is rejected.</summary>
    public static DomainBlockSeverity Suspend { get; } = new("suspend");

    /// <summary>
    /// <c>noop</c>: Nothing is limited but what <see cref="Admin.AdminDomainBlock.RejectMedia"/> and
    /// <see cref="Admin.AdminDomainBlock.RejectReports"/> say. Only moderators see such blocks
    /// (<see cref="Admin.AdminDomainBlocksApi"/>).
    /// </summary>
    public static DomainBlockSeverity Noop { get; } = new("noop");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static DomainBlockSeverity IOpenEnum<DomainBlockSeverity>.FromValue(string value) => new(value);
}
