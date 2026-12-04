using System.Text.Json.Serialization;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>PUT /api/v1/admin/reports/:id</c>; a null member is left out.
/// </summary>
internal sealed record AdminReportUpdateBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ReportCategory? Category { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? RuleIds { get; init; }
}
