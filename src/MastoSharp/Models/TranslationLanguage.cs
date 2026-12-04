namespace Oire.MastoSharp.Models;

/// <summary>
/// A language a server translates posts from, with the languages it translates them into (<see
/// cref="Api.InstanceApi.GetTranslationLanguagesAsync"/>).
/// </summary>
public sealed record TranslationLanguage {
    /// <summary>
    /// Gets the language of the original post, as an ISO 639 code; <c>und</c> for a post whose language is not known,
    /// which the server detects.
    /// </summary>
    public string Source { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the languages the server translates into.</summary>
    public IReadOnlyList<string> Targets { get; init => field = value ?? []; } = [];
}
