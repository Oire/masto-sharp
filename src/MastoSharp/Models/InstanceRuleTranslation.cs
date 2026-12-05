namespace Oire.MastoSharp.Models;

/// <summary>A rule in another language (<see cref="InstanceRule.Translations"/>). Mastodon 4.4.</summary>
public sealed record InstanceRuleTranslation {
    /// <summary>Gets the rule.</summary>
    public string Text { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the longer explanation, or an empty string when there is none.</summary>
    public string Hint { get; init => field = value ?? string.Empty; } = string.Empty;
}
