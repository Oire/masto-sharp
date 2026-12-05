using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>POST /api/v1/admin/dimensions</c>: the keys, the period as ISO 8601 dates,
/// and what some keys need; a null member is left out.
/// </summary>
internal sealed record AdminDimensionsBody {
    public IReadOnlyList<AdminDimensionKey> Keys { get; init; } = [];

    public DateOnly StartAt { get; init; }

    public DateOnly EndAt { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Limit { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsTagBody? TagServers { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsTagBody? TagLanguages { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceAccounts { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceLanguages { get; init; }
}
