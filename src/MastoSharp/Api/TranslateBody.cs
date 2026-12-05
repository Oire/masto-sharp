namespace Oire.MastoSharp.Api;

/// <summary>The JSON body of a translation into a given language (<c>{"lang": …}</c>).</summary>
internal sealed record TranslateBody {
    public string Lang { get; init; } = string.Empty;
}
