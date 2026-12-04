namespace Oire.MastoSharp.Api;

/// <summary>The JSON body of a vote in a poll (<c>{"choices": […]}</c>).</summary>
internal sealed record VoteBody {
    public IReadOnlyList<int> Choices { get; init; } = [];
}
