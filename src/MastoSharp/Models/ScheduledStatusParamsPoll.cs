using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>The poll a scheduled status is to be posted with (<see cref="ScheduledStatusParams.Poll"/>).</summary>
public sealed record ScheduledStatusParamsPoll {
    /// <summary>Gets the poll's options, in order.</summary>
    public IReadOnlyList<string> Options { get; init => field = value ?? []; } = [];

    /// <summary>Gets how long the poll is to stay open once posted, in seconds.</summary>
    public int ExpiresIn { get; init; }

    /// <summary>
    /// Gets whether voters may choose more than one option, or <see langword="null"/> when the post
    /// did not say (no).
    /// </summary>
    [JsonConverter(typeof(FlexibleBooleanConverter))]
    public bool? Multiple { get; init; }

    /// <summary>
    /// Gets whether the vote counts are hidden until the poll ends, or <see langword="null"/> when
    /// the post did not say (no).
    /// </summary>
    [JsonConverter(typeof(FlexibleBooleanConverter))]
    public bool? HideTotals { get; init; }
}
