using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>POST /api/v1/admin/retention</c>: the period as ISO 8601 dates, and the
/// frequency, left out for the server's default.
/// </summary>
internal sealed record AdminRetentionBody {
    public DateOnly StartAt { get; init; }

    public DateOnly EndAt { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminCohortFrequency? Frequency { get; init; }
}
