namespace Oire.MastoSharp.Models;

/// <summary>A server's terms of service (<see cref="Api.InstanceApi.GetTermsOfServiceAsync"/>). Mastodon 4.4.</summary>
public sealed record TermsOfService {
    /// <summary>Gets the day these terms take or took effect.</summary>
    public DateOnly EffectiveDate { get; init; }

    /// <summary>Gets whether these terms are in effect now.</summary>
    public bool Effective { get; init; }

    /// <summary>Gets the terms (HTML, untrusted).</summary>
    public string Content { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the day newer terms take effect, or <see langword="null"/> when there are none.</summary>
    public DateOnly? SucceededBy { get; init; }
}
