using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>POST /api/v1/admin/domain_blocks</c> and <c>PUT …/:id</c>, made from
/// <see cref="AdminDomainBlockParameters"/>; a null member is left out.
/// </summary>
internal sealed record AdminDomainBlockBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Domain { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DomainBlockSeverity? Severity { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? RejectMedia { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? RejectReports { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PrivateComment { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PublicComment { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Obfuscate { get; init; }
}
