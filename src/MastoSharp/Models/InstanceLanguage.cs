namespace Oire.MastoSharp.Models;

/// <summary>A language a server knows (<see cref="Api.InstanceApi.GetLanguagesAsync"/>). Mastodon 4.0.</summary>
public sealed record InstanceLanguage {
    /// <summary>Gets the language's ISO 639 code.</summary>
    public string Code { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the language's name, in English.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;
}
