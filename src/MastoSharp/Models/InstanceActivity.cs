namespace Oire.MastoSharp.Models;

/// <summary>A server's activity in one week (<see cref="Api.InstanceApi.GetActivityAsync"/>).</summary>
public sealed record InstanceActivity {
    /// <summary>Gets midnight at the start of the week.</summary>
    public DateTimeOffset Week { get; init; }

    /// <summary>Gets how many posts were written in the week.</summary>
    public long Statuses { get; init; }

    /// <summary>Gets how many users signed in during the week.</summary>
    public long Logins { get; init; }

    /// <summary>Gets how many users signed up during the week.</summary>
    public long Registrations { get; init; }
}
