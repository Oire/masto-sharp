using System.Collections.ObjectModel;

namespace Oire.MastoSharp.Models;

/// <summary>One of a server's rules.</summary>
public sealed record InstanceRule {
    /// <summary>Gets the rule's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the rule.</summary>
    public string Text { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets a longer explanation of the rule, or an empty string when there is none. Mastodon 4.3.</summary>
    public string Hint { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the rule's translations, by locale code. Mastodon 4.4; empty when the server sent none.</summary>
    public IReadOnlyDictionary<string, InstanceRuleTranslation> Translations {
        get;
        init => field = value ?? ReadOnlyDictionary<string, InstanceRuleTranslation>.Empty;
    } = ReadOnlyDictionary<string, InstanceRuleTranslation>.Empty;
}
