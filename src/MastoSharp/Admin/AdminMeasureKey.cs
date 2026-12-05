using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// Which quantitative data <see cref="AdminMetricsApi.GetMeasuresAsync"/> reads
/// (<see cref="AdminMeasure.Key"/>). An open set: a value the library does not know is kept as the
/// server sent it, and sent as given.
/// </summary>
/// <param name="Value">The wire value, or <see langword="null"/> for none.</param>
[JsonConverter(typeof(OpenEnumConverter<AdminMeasureKey>))]
public readonly record struct AdminMeasureKey(string? Value): IOpenEnum<AdminMeasureKey> {
    /// <summary>The local users active in the period (<c>active_users</c>).</summary>
    public static AdminMeasureKey ActiveUsers { get; } = new("active_users");

    /// <summary>The users who joined in the period (<c>new_users</c>).</summary>
    public static AdminMeasureKey NewUsers { get; } = new("new_users");

    /// <summary>The favorites, boosts and replies local posts received in the period (<c>interactions</c>).</summary>
    public static AdminMeasureKey Interactions { get; } = new("interactions");

    /// <summary>The reports filed in the period (<c>opened_reports</c>).</summary>
    public static AdminMeasureKey OpenedReports { get; } = new("opened_reports");

    /// <summary>The reports resolved in the period (<c>resolved_reports</c>).</summary>
    public static AdminMeasureKey ResolvedReports { get; } = new("resolved_reports");

    /// <summary>The accounts that used a hashtag in the period, for its ID (<c>tag_accounts</c>).</summary>
    public static AdminMeasureKey TagAccounts { get; } = new("tag_accounts");

    /// <summary>The posts that used a hashtag in the period, for its ID (<c>tag_uses</c>).</summary>
    public static AdminMeasureKey TagUses { get; } = new("tag_uses");

    /// <summary>The servers whose posts used a hashtag in the period, for its ID (<c>tag_servers</c>).</summary>
    public static AdminMeasureKey TagServers { get; } = new("tag_servers");

    /// <summary>
    /// The accounts of another server found in the period, for its domain (<c>instance_accounts</c>).
    /// </summary>
    public static AdminMeasureKey InstanceAccounts { get; } = new("instance_accounts");

    /// <summary>
    /// The space media from another server took in the period, for its domain (<c>instance_media_attachments</c>).
    /// </summary>
    public static AdminMeasureKey InstanceMediaAttachments { get; } = new("instance_media_attachments");

    /// <summary>
    /// The reports against accounts of another server in the period, for its domain (<c>instance_reports</c>).
    /// </summary>
    public static AdminMeasureKey InstanceReports { get; } = new("instance_reports");

    /// <summary>The posts from another server in the period, for its domain (<c>instance_statuses</c>).</summary>
    public static AdminMeasureKey InstanceStatuses { get; } = new("instance_statuses");

    /// <summary>
    /// The follows of local users to another server's accounts in the period, for its domain (<c>instance_follows</c>).
    /// </summary>
    public static AdminMeasureKey InstanceFollows { get; } = new("instance_follows");

    /// <summary>
    /// The follows of another server's accounts to local users in the period, for its domain
    /// (<c>instance_followers</c>).
    /// </summary>
    public static AdminMeasureKey InstanceFollowers { get; } = new("instance_followers");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static AdminMeasureKey IOpenEnum<AdminMeasureKey>.FromValue(string value) => new(value);
}
