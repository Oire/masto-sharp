namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// The live suite's test collection: its tests run one at a time, so that one test's posts and
/// follows never land in another's timeline or notifications halfway through.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LiveCollection {
    /// <summary>The collection's name.</summary>
    public const string Name = "Live";
}
