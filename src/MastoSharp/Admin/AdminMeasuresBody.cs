using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// The JSON body of <c>POST /api/v1/admin/measures</c>: the keys, the period as ISO 8601 dates,
/// and what some keys need; a null member is left out.
/// </summary>
internal sealed record AdminMeasuresBody {
    public IReadOnlyList<AdminMeasureKey> Keys { get; init; } = [];

    public DateOnly StartAt { get; init; }

    public DateOnly EndAt { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsTagBody? TagAccounts { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsTagBody? TagUses { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsTagBody? TagServers { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceAccounts { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceMediaAttachments { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceReports { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceStatuses { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceFollows { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminMetricsDomainBody? InstanceFollowers { get; init; }
}
