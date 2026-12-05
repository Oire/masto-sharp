namespace Oire.MastoSharp.Api;

/// <summary>The JSON body that moves a scheduled status (<c>{"scheduled_at": …}</c>).</summary>
internal sealed record RescheduleBody {
    public DateTimeOffset ScheduledAt { get; init; }
}
